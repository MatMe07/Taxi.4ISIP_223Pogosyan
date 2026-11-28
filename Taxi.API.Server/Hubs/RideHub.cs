using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Taxi.API.Server.Models;
using Taxi.Core.SharedHub;
using Taxi.Core.Models.DB;
using Taxi.API.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.EntityFrameworkCore.SqlServer.Query.Internal;
using Taxi.Core.Models.Order;
using Taxi.Core.Models.Map;

namespace Taxi.API.Server.Hubs
{
    [Authorize]
    public class RideHub : Hub<IRideContract> 
    {
        private readonly TaxiBaseContext _context;
        private readonly ILogger<RideHub> _logger;
        private readonly IMemoryCache _cache;

        public RideHub(TaxiBaseContext context, ILogger<RideHub> logger, IMemoryCache cache) 
        {
            _context = context;
            _logger = logger;
            _cache = cache;
        }
        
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

        public async Task takeOrder(int orderId, RoutePoint pointDriver)
        {
            var order = await _context.Orders.FirstOrDefaultAsync(o=>o.Id == orderId);
            if (order?.DriverId == null)
            {
                if (int.TryParse(Context.UserIdentifier, out int driverId))
                {
                    order.DriverId = driverId;
                    var groupName = $"order:{orderId}";

                    await AddToGroup(groupName);
                    await SendClientAcceptOrder(orderId, driverId, pointDriver);
                }
            }
        }

        public async Task SendClientAcceptOrder(int orderId, int driverId, RoutePoint pointDriver)
        {
            var groupName = $"order:{orderId}";

            //_cache.TryGetValue(groupName, out GetDriverRequest request);
            //var vehicleDriver = await  _context.Waybills.Include(v=>v.Vehicle).FirstOrDefaultAsync(w => w.DriverId == driverId);
            var driver = await _context.DriverProfiles.Include(u=>u.User).Include(d=>d.Waybills).FirstOrDefaultAsync(d => d.Id == driverId) ;
            var driverVehicle = driver.Waybills.First().Vehicle;
            var dataMessage = new SendClientAcceptOrder
            {
                OrderId = orderId,
                AddressDriver = pointDriver,
                RatingDriver = driver.Rating,
                DriverName = driver.User.FirstName,
                DriverPoezdok = driver.CountPoezdok,
                VehicleNumber = driverVehicle.GovNumber,
                VehicleColor = driverVehicle.Color,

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

            await base.OnDisconnectedAsync(exception);
        }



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
