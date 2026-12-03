using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.SqlServer.Query.Internal;
using Microsoft.Extensions.Caching.Memory;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using Taxi.API.Server.Models;
using Taxi.API.Server.Services;
using Taxi.Core.Models.DB;
using Taxi.Core.Models.Map;
using Taxi.Core.Models.Order;
using Taxi.Core.SharedHub;

namespace Taxi.API.Server.Hubs
{
    [Authorize]
    public class RideHub(TaxiBaseContext context, ILogger<RideHub> logger, IMemoryCache cache, OrderService orderService, DriverAssignmentService driverAssignment) : Hub<IRideContract> 
    {
        private readonly TaxiBaseContext _context = context;
        private readonly ILogger<RideHub> _logger = logger;
        private readonly IMemoryCache _cache = cache;
        private readonly DriverAssignmentService _driverAssignment = driverAssignment;
        private readonly OrderService _orderService = orderService;

        public override async Task OnConnectedAsync()
        {
            var userIdentifier = Context.UserIdentifier;
            var connectionId = Context.ConnectionId;

            _logger.LogInformation(
                "SignalR Connect | ConnectionId: {ConnectionId} | UserIdentifier: '{UserId}'",
                connectionId,
                userIdentifier ?? "NULL"
            );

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
                await _context.SaveChangesAsync();
            }
            var d = Groups;
            if (order.DriverId != null)
                _driverAssignment.SetDriverStatus(order.Driver.UserId, DriverStatus.Free);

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
            //skippedDrivers.TryAdd(skipedUserID, isSkipDriver);
            //var cacheKey = $"CancelingDrivers:{orderId}";
            //if (!int.TryParse(Context.UserIdentifier, out int skipedUserID))
            //    return;
            //var skippedUser = await _context.Users.Include(d=>d.DriverProfile).FirstOrDefaultAsync(u => u.Id == skipedUserID);
            //if (skippedUser?.DriverProfile == null)
            //    return;


            //var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == orderId);
            //if (order == null || order.DriverId != null || order.CancelledAt != null)
            //    return;

            //if (driverRequest == null) return;
            //if (!_cache.TryGetValue(cacheKey, out List<int>? cancelingDrivers) || cancelingDrivers == null)
            //{
            //    cancelingDrivers = [];
            //}
            //if (!cancelingDrivers.Contains(skippedUser.DriverProfile.Id))
            //{
            //    cancelingDrivers.Add(skippedUser.DriverProfile.Id);
            //    var ttl = TimeSpan.FromSeconds(driverRequest.orderRequest.RouteInfo.DurationSeconds) + TimeSpan.FromHours(1);

            //    _cache.Set(cacheKey, cancelingDrivers, ttl);
            //}
            //var driverId = 2;
            ////var driverId = _orderService.GetFreeDriver(orderId);
            //var user = await _context.Users.FirstOrDefaultAsync(u => u.DriverProfile.Id == driverId);
            //if (driverId == 0 || user == null) return;
            //Debug.WriteLine(user.Id);
            //if ( user.Id == skipedUserID)
            //{
            //    if (isSkipDriver) return;
            //    await Task.Delay(TimeSpan.FromSeconds(5));
            //    var OrderInDB = await _context.Orders.FirstOrDefaultAsync(o=>o.Id == driverRequest.OrderId);
            //    if (OrderInDB?.CancelledAt == null && OrderInDB?.DriverId == null)
            //        await Clients.User(user.Id.ToString()).NewOrder(driverRequest ?? new());

            //    return;
            //}
            //await Clients.User(user.Id.ToString()).NewOrder(driverRequest ?? new());
        }


        public void UpdateStatusDriver()
        {
            _logger.LogInformation("UpdateStatusDriver | {UserID}", Context.UserIdentifier);
            _driverAssignment.UpdateStatusDriver(int.Parse(Context.UserIdentifier));   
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

            await Clients.OthersInGroup(groupName).AcceptOrder(dataMessage);

        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            _logger.LogInformation(
                "SignalR Disconnect | ConnectionId: {ConnectionId} | UserIdentifier: '{UserId}' | Error: {Error}",
                Context.ConnectionId,
                Context.UserIdentifier ?? "NULL",
                exception?.Message ?? "None"
            );
            _driverAssignment.RemoveStatusDriver(int.Parse(Context.UserIdentifier));
            await base.OnDisconnectedAsync(exception);
        }


        //public async Task CancelOrder()
        //{
        //    //Clients.Group("").
        //}

        public async Task GetDriver(int orderId)
        {
            Console.WriteLine($"[Сервер получил]: {orderId}");
            //var order = await _context.Orders.FirstOrDefaultAsync(o=>o.Id ==  orderId);
            //var clientDto = new ClientProfileDTO
            //{
            //    Id = order.ClientId,
            //    DefaultPaymentMethodId = order.Client.DefaultPaymentMethodId,
            //    DefaultPaymentMethodName = order.Client.DefaultPaymentMethod.Name,
            //    Rating = order.Client.Rating,
            //    CreatedAt = order.Client.CreatedAt,
            //};
            //var tariffDto = new TariffDTO
            //{

            //};
            //await Clients.All.NewOrder(new OrderDTO
            //{
            //    Id  = orderId,
            //    Client = clientDto,
            //    Status = order.Status.Name,
            //    Tariff = tariffDto,
            //    OtkudaAddress = order.OtkudaAddress,
            //    KudaAddress = order.KudaAddress,
            //    PaymentMethod = order.PaymentMethod.Name,
            //    PaymentAmount = order.PaymentAmount,
            //    PaidAt = order.PaidAt,
            //    CreatedAt = order.CreatedAt,
            //    CancelledAt = order.CancelledAt,
            //    CancelReason   = order.CancelReason,
            //});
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
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
        }
    }
}
