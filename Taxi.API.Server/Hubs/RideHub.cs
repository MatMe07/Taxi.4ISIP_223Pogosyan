using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.SqlServer.Query.Internal;
using Microsoft.Extensions.Caching.Memory;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Security.Claims;
using Taxi.API.Server.Models;
using Taxi.API.Server.Services;
using Taxi.Core.Models.DB;
using Taxi.Core.Models.Map;
using Taxi.Core.Models.Order;
using Taxi.Core.SharedHub;

namespace Taxi.API.Server.Hubs
{
    [Authorize]
    public class RideHub(TaxiBaseContext context, ILogger<RideHub> logger, IMemoryCache cache, DriverAssignmentService driverAssignment) : Hub<IRideContract> 
    {
        private readonly TaxiBaseContext _context = context;
        private readonly ILogger<RideHub> _logger = logger;
        private readonly IMemoryCache _cache = cache;
        private readonly DriverAssignmentService _driverAssignment = driverAssignment;
        //private readonly OrderService _orderService = orderService;


        private async Task<DateTimeOffset?> GetActiveWaybillEndAsync(int userId)
        {
            var driver = await _context.DriverProfiles.FirstOrDefaultAsync(d => d.UserId == userId);
            if (driver == null) return null;
            var waybill = await _context.Waybills
                .Where(w => w.DriverId == driver.Id && w.ReturnTime == null)
                .OrderByDescending(w => w.Id)
                .FirstOrDefaultAsync();
            if (waybill == null) return null;
            return new DateTimeOffset(waybill.StartedAt.AddHours(24));
        }

        private async Task<bool> TryExpireWaybillAsync(int userId)
        {
            var driver = await _context.DriverProfiles.FirstOrDefaultAsync(d => d.UserId == userId);
            if (driver == null) return false;
            var waybill = await _context.Waybills.Include(w => w.Shift)
                .Where(w => w.DriverId == driver.Id && w.ReturnTime == null)
                .OrderByDescending(w => w.Id)
                .FirstOrDefaultAsync();
            if (waybill == null) return false;

            var endsAt = waybill.StartedAt.AddHours(24);
            var now = DateTime.UtcNow;
            if (now < endsAt) return false;

            waybill.ReturnTime = endsAt;
            var shift = waybill.Shift;
            if (shift != null && shift.ClosedAt == null)
            {
                shift.ClosedAt = now;
                shift.OrdersCount = await _context.Orders.CountAsync(o =>
                    o.DriverId == driver.Id && o.CancelledAt == null &&
                    o.CreatedAt >= shift.OpenedAt && o.CreatedAt <= now);
            }
            await _context.SaveChangesAsync();
            return true;
        }

        private async Task ExpireAndAbortAsync(int userId)
        {
            await TryExpireWaybillAsync(userId);
            _driverAssignment.RemoveStatusDriver(userId);
            await Clients.Caller.WaybillExpired("Путевой лист истек. Создайте новый путевой лист");
            Context.Abort();
        }

        private async Task TryFreeDriverAsync(int userId)
        {
            if (!_driverAssignment._cache._activeDriversIds.ContainsKey(userId)) return;
            var endsAt = await GetActiveWaybillEndAsync(userId);
            if (endsAt == null || DateTimeOffset.UtcNow >= endsAt)
            {
                await ExpireAndAbortAsync(userId);
                return;
            }
            _driverAssignment.SetDriverStatus(userId, DriverStatus.Free);
        }

        public override async Task OnConnectedAsync()
        {
            if (!int.TryParse(Context.UserIdentifier, out int userId)) return;
            var connectionId = Context.ConnectionId;
            if (!int.TryParse(Context.User?.FindFirst(ClaimTypes.Role)?.Value, out int roleId)) return ;


            _logger.LogInformation(
                "SignalR Connect | ConnectionId: {ConnectionId} | UserIdentifier: '{UserId}' | RoleId: {roleId}",
                connectionId,
                userId,
                roleId
            );

            if (roleId == 2)
            {
                var waybill = await _context.Waybills.Include(w => w.Shift).FirstOrDefaultAsync(w => w.ReturnTime == null && w.Driver.UserId == userId);

                if (waybill == null)
                {
                    Context.Abort();
                    return;
                }
                var shift = waybill.Shift;
                if (shift != null && shift.ClosedAt != null)
                {
                    Context.Abort();
                    return;
                }

                var endsAt = new DateTimeOffset(waybill.StartedAt.AddHours(24));
                if (DateTimeOffset.UtcNow >= endsAt)
                {
                    await ExpireAndAbortAsync(userId);
                    return;
                }
                if (_driverAssignment._cache._activeDriversIds.ContainsKey(userId))
                    _driverAssignment.SetDriverStatus(userId, endsAt);
            }
            await base.OnConnectedAsync();
        }


        public async Task TakeOrder(int orderId, RoutePoint pointDriver)
        {
            if (!int.TryParse(Context.UserIdentifier, out int userId)) return;
            
            var order = await _context.Orders.FirstOrDefaultAsync(o=>o.Id == orderId);
            
            if (order.CancelledAt != null) {
                _driverAssignment.TryClearOfferDriverStatus(orderId, userId);
                await Clients.Client(Context.ConnectionId).TimeIsUp();
                return;
            }
            if (order?.DriverId == null)
            {
                var user = await _context.Users.Include(d => d.DriverProfile).FirstOrDefaultAsync(u => u.Id == userId);
                order.DriverId = user.DriverProfile.Id;

                if (!_driverAssignment._cache._activeDriversIds.TryGetValue(user.Id, out var driverState)
                    || driverState.Status != DriverStatus.Offered || driverState.OfferOrderId != orderId)
                {
                    return;
                }
                if (driverState.OfferExpiresAt <= DateTimeOffset.UtcNow)
                {
                    _driverAssignment.TryClearOfferDriverStatus(orderId, driverState.UserId);
                    await Clients.Client(Context.ConnectionId).TimeIsUp();
                    return;
                }
                order.StatusId = 2;
                await _context.SaveChangesAsync();
                var groupName = $"order:{orderId}";

                _driverAssignment.SetDriverStatus(userId, DriverStatus.Busy);

                await AddToGroup(groupName);
                await SendClientAcceptOrder(orderId, order.DriverId ?? 0, pointDriver);
                await Clients.Client(Context.ConnectionId).OrderAssigned();

            }
        }

        public async Task CancelOrderAsync(int orderID)
        {

            var groupname = $"order:{orderID}";
            var userId = int.Parse(Context.UserIdentifier);
            _logger.LogInformation(
                "SignalR cancelOrderAsync | GroupName: {groupName} | UserIdentifier: '{UserId}' ",
                groupname,
                userId
                );

            var order = await _context.Orders.Include(d=>d.Driver).FirstOrDefaultAsync(o => o.Id == orderID);
            if (order != null)
            {
                order.CancelledAt = DateTime.Now;
                order.StatusId = 5;
                await _context.SaveChangesAsync();
            }
            if (order?.DriverId != null)
                await TryFreeDriverAsync(order.Driver.UserId);

            await Clients.OthersInGroup(groupname).CancelOrder(orderID);
            await RemoveFromGroup(groupname);
            _cache.Remove(groupname);
        }

        

        public void SkipOrderAsync(int orderId, byte isSkipDriver)
        {
            if (!int.TryParse(Context.UserIdentifier, out int skipedUserID))
                return;
            _logger.LogInformation("skipOrderAsync | {orderId} | {isSkipDriver}",
                orderId, isSkipDriver);

            _driverAssignment.SetDriverSkippedOrder(orderId, skipedUserID, isSkipDriver);
        }


        public async Task UpdateStatusDriver()
        {
            if (!int.TryParse(Context.UserIdentifier, out int userId)) return;
            _logger.LogInformation("UpdateStatusDriver | {UserID}", Context.UserIdentifier);

            _driverAssignment._cache._activeDriversIds.TryGetValue(userId, out var state);

            if (state != null && state.Status == DriverStatus.Busy)
            {
                _driverAssignment.UpdateStatusDriver(userId);
                return;
            }

            var endsAt = state?.WaybillEndsAt;
            if (endsAt == null)
            {
                endsAt = await GetActiveWaybillEndAsync(userId);
                if (endsAt == null)
                {
                    await ExpireAndAbortAsync(userId);
                    return;
                }
                _driverAssignment.SetDriverStatus(userId, endsAt.Value);
            }

            if (DateTimeOffset.UtcNow >= endsAt.Value)
            {
                await ExpireAndAbortAsync(userId);
                return;
            }

            _driverAssignment.UpdateStatusDriver(userId);
        }

        public async Task SendClientAcceptOrder(int orderId, int driverId, RoutePoint pointDriver)
        {
            var groupName = $"order:{orderId}";

            //_cache.TryGetValue(groupName, out GetDriverRequest request);
            //var vehicleDriver = await  _context.Waybills.Include(v=>v.Vehicle).FirstOrDefaultAsync(w => w.DriverId == driverId);
            var driver = await _context.DriverProfiles.Include(w=>w.Waybills).ThenInclude(v=>v.Vehicle).FirstOrDefaultAsync(d => d.Id == driverId) ;
            var driverVehicle = driver.Waybills.First()?.Vehicle;
            var dataMessage = new SendClientAcceptOrder
            {
                OrderId = orderId,
                AddressDriver = pointDriver,
                RatingDriver = driver.Rating,
                DriverName = driver.User.FirstName,
                DriverPoezdok = driver.CountPoezdok,
                VehicleNumber = driverVehicle.GovNumber,
                VehicleColor = driverVehicle.Color,
                VehicleModel = driverVehicle.Model

            };

            await Clients.OthersInGroup(groupName).AcceptOrderAsync(dataMessage);

        }

        public async Task StartTripAsync(int orderId)
        {
            var groupName = $"order:{orderId}";
            var order = await _context.Orders.Include(d=>d.Driver).FirstOrDefaultAsync(o => o.Id == orderId);
            order.StatusId = 3;
            var driver = order.Driver;
            //var driverVehicle = await _context.Waybills.Where().FirstOrDefault(d=>d.ReturnTime == null);
            var waybill = await _context.Waybills.FirstOrDefaultAsync(w => w.ReturnTime == null && w.DriverId == order.DriverId);

            var driverEarning = order.PaymentAmount * (driver.SalaryRate / 100m);
            var newPoezdka = new Poezdka
            {
                Order = order,
                VehicleId = waybill.VehicleId,
                StartedAt = DateTime.UtcNow,
                DriverEarning = driverEarning,
            };
            await _context.Poezdkas.AddAsync(newPoezdka);
            await _context.SaveChangesAsync();

            await Clients.Group(groupName).StartTripAsync();

        }
        public async Task CompeteTrip(int orderId)
        {
            var groupName = $"order:{orderId}";
            var order = await _context.Orders.Include(d => d.Driver).FirstOrDefaultAsync(o => o.Id == orderId);
            order.StatusId = 4;
            var poezdka = await _context.Poezdkas.FirstOrDefaultAsync(p=>p.OrderId ==  orderId);
            poezdka.FinishedAt = DateTime.UtcNow;

            var driverPayout = new DriverPayout
            {
                DriverId = order.DriverId ?? 1,
                Amount = poezdka.DriverEarning,
                PaidAt = DateTime.UtcNow,
                PaymentMethodId = order.PaymentMethodId,
            };
            await _context.DriverPayouts.AddAsync(driverPayout);
            await _context.SaveChangesAsync();
            //if (order?.DriverId != null)
            //    _driverAssignment.SetDriverStatus(order.Driver.UserId, DriverStatus.Free);

            await Clients.Group(groupName).CompeteTripAsync();
        }

        //public async Task SetFreeStatusAsync()
        //{
        //    if (!int.TryParse(Context.UserIdentifier, out int userId)) return;

        //    _driverAssignment.SetDriverStatus(userId, DriverStatus.Free);

        //}

        public async Task SendRouteInfoFromTo(int orderId, RouteInfo routeInfo)
        {
            var groupName = $"order:{orderId}";
            await Clients.Group(groupName).SendRouteInfoFromToAsync(orderId, routeInfo);
        }

        //public async Task DisconnectAsync()

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            if (!int.TryParse(Context.UserIdentifier, out var userId)) return;

            if (!int.TryParse(Context.User?.FindFirst(ClaimTypes.Role)?.Value, out int roleId)) return;
            _logger.LogInformation(
                "SignalR Disconnect | ConnectionId: {ConnectionId} | UserIdentifier: '{UserId}' | roleId: {roleId} | Error: {Error}",
                Context.ConnectionId,
                Context.UserIdentifier ?? "NULL",
                roleId,
                exception?.Message ?? "None"
            );

            if (roleId == 2)
            {
                
                var driver = await _context.DriverProfiles.Include(s => s.Waybills).ThenInclude(s => s.Shift).FirstOrDefaultAsync(d => d.UserId == userId);
                var waybill = await _context.Waybills.Where(w => w.DriverId == driver.Id).OrderByDescending(w => w.Id)
                    .Include(waybill => waybill.Shift).FirstOrDefaultAsync();

                if (waybill != null || waybill?.ReturnTime == null)
                {

                    var now = DateTime.UtcNow;
                    
                    if (waybill?.StartedAt.AddHours(24) <= now)
                    {
                        var shift = waybill.Shift;
                        if (shift != null)
                        {
                            //await _context.Shifts.Include(s => s.Waybill).Where(s => s.Waybill.DriverId == driver.Id && s.ClosedAt == null)
                            //    .OrderByDescending(s => s.OpenedAt)
                            //    .FirstOrDefaultAsync();
                            shift.ClosedAt = now;
                            shift.OrdersCount = await _context.Orders.CountAsync(o => o.DriverId == driver.Id && o.CancelledAt == null && o.CreatedAt >= shift.OpenedAt && o.CreatedAt <= now);
                            await _context.SaveChangesAsync();

                        }
                    }
                }

            }
            _driverAssignment.RemoveStatusDriver(int.Parse(Context.UserIdentifier));
            await base.OnDisconnectedAsync(exception);
        }


        public async Task ArrivedToClient(int orderId)
        {
            await Clients.OthersInGroup($"order:{orderId}").ArrivedToClientAsync();
        }

        public async Task AddToGroup(string groupName)
        {
            _logger.LogInformation(
                "SignalR AddToGroup | GroupName: {groupName} | UserIdentifier: '{UserId}' ",
                groupName,
                Context.UserIdentifier
                );
            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

        }
        public async Task RemoveFromGroup(string groupName)
        {
            if (!int.TryParse(Context.UserIdentifier, out int userId)) return;
            if (!int.TryParse(Context.User.FindFirstValue(ClaimTypes.Role), out int roleId)) return;

            await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);

            if (roleId == 2)
                await TryFreeDriverAsync(userId);

        }
    }
}
