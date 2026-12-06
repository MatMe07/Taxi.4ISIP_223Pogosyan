
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Diagnostics;
using System.Threading.Channels;
using System.Threading.Tasks;
using Taxi.API.Server.Hubs;
using Taxi.API.Server.Models;
using Taxi.Core.Models.Order;

namespace Taxi.API.Server.Services
{
    public class OrderDispatcherWorder : BackgroundService
    {
        private readonly Channel<int> _channel;
        private readonly IHubContext<RideHub> _hubContext;
        private readonly IServiceScopeFactory _serviceScopeFactory;
        //private readonly IMemoryCache _cache;
        private readonly ILogger<OrderDispatcherWorder> _logger;
        //private readonly DriverAssignmentService _driverAssignment;


        public OrderDispatcherWorder(Channel<int> channel, IHubContext<RideHub> hubContext, IServiceScopeFactory serviceScopeFactory, ILogger<OrderDispatcherWorder> logger)
        {
            _channel = channel;
            _hubContext = hubContext;
            _serviceScopeFactory = serviceScopeFactory;
            _logger = logger;
        }



        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await foreach (var orderId in _channel.Reader.ReadAllAsync(stoppingToken))
            {
                _logger.LogInformation("Order Dispatch | orderID: {orderId}", orderId);
                using var scope = _serviceScopeFactory.CreateScope();
                var _driverAssignment = scope.ServiceProvider.GetRequiredService<DriverAssignmentService>();

                _driverAssignment._memoryCache.TryGetValue($"order:{orderId}", out GetDriverRequest? driverRequest);
                if (driverRequest == null) continue;
                var userId = await _driverAssignment.FindAndLockDriver(orderId, driverRequest.TariffName);
                if (userId == null)
                {
                    if (driverRequest == null) continue;
                    //Debug.WriteLine(driverRequest.orderRequest.CreateAt - DateTimeOffset.UtcNow);
                    if(DateTimeOffset.UtcNow-driverRequest.orderRequest.CreateAt  > TimeSpan.FromMinutes(4))
                    {
                        await _hubContext.Clients.Group($"order:{orderId}").SendAsync("CancelOrder", orderId,
                            "Свободных машин не нашлось",
                            "Рядом сейчас нет доступных водителей. Попробуйте заказать снова через пару минут", stoppingToken);
                        continue;
                    }
                    else if(DateTimeOffset.UtcNow - driverRequest.orderRequest.CreateAt  > TimeSpan.FromMinutes(2))
                    {
                        //var _context = scope.ServiceProvider.GetRequiredService<TaxiBaseContext>();
                        //var UserClient = await _context.Users.FirstOrDefaultAsync(u => u.ClientProfile.Id == driverRequest.orderRequest.ClientId);
                        await _hubContext.Clients.Group($"order:{orderId}").SendAsync("OrderDelayed", "Водителей рядом сейчас мало, но мы продолжаем искать...", stoppingToken);
                        //continue;
                    }
                        _ = RetryLaterOrderAsync(orderId, TimeSpan.FromSeconds(2), stoppingToken);
                    continue;
                }
                //_cache.Set($"driver:offer:{driverID}", orderId, TimeSpan.FromSeconds(5));
                //_driverAssignment.SetDriverStatus(userId.Value, DriverStatus.Offered);


                await _hubContext.Clients.User(userId.ToString()).SendAsync("NewOrder", driverRequest, stoppingToken);

                await DispatchOrderAsync(orderId, userId.Value, TimeSpan.FromSeconds(6), stoppingToken);
            }
        }

        private async  Task RetryLaterOrderAsync(int orderID, TimeSpan timeSpan,  CancellationToken stoppingToken)
        {
            await Task.Delay(timeSpan, stoppingToken);
            await _channel.Writer.WriteAsync(orderID, stoppingToken);
        }

        private async Task DispatchOrderAsync(int orderId, int userId, TimeSpan timeout, CancellationToken stoppingToken)
        {
            await Task.Delay(timeout, stoppingToken);
            using var scope = _serviceScopeFactory.CreateScope();
            var _context = scope.ServiceProvider.GetRequiredService<TaxiBaseContext>();
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == orderId);

            if (order != null && order.DriverId == null && order.CancelledAt == null)
            {
                var _driverAssignment = scope.ServiceProvider.GetRequiredService<DriverAssignmentService>();
                _driverAssignment.TryClearOfferDriverStatus(orderId, userId);

                await _channel.Writer.WriteAsync(orderId, stoppingToken);
            }
        }
    }
}
