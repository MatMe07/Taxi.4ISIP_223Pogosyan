using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Web.WebView2.Core;
using System.Diagnostics;
using System.Threading.Channels;
using Taxi.API.Server.Hubs;
using Taxi.API.Server.Models;
using Taxi.Core.Models.DB;
using Taxi.Core.Models.Order;
using Taxi.Core.SharedHub;

namespace Taxi.API.Server.Services
{
    public class OrderService : BaseService
    {
        private readonly ChannelWriter<int> _channelWriter;
        private readonly IHubContext<RideHub, IRideContract> _hubContext;
        private readonly IMemoryCache _cache;
        public OrderService(TaxiBaseContext context, IHubContext<RideHub, IRideContract> hubContext, IMemoryCache cache, Channel<int> channel) : base(context)
        {
            _hubContext = hubContext;
            _cache = cache;
            _channelWriter = channel;
        }


        public  async Task SendDriversNewOrder(OrderRequest orderRequest, int orderId, string clientName, string paymentMethodName, decimal rating, string tariffName)
        {
            var driverRequest = new GetDriverRequest
            {
                OrderId = orderId,
                ClientName = clientName,
                PaymentMethodName = paymentMethodName,
                Rating = rating,
                TariffName = tariffName,
                orderRequest = orderRequest
            };

            var ttl = TimeSpan.FromSeconds(orderRequest.RouteInfo.DurationSeconds) + TimeSpan.FromHours(1);
            _cache.Set($"order:{orderId}", driverRequest, new MemoryCacheEntryOptions { Size = driverRequest.orderRequest.RouteInfo.Coordinates.Count, SlidingExpiration = ttl });

            //int driverId = GetFreeDriver(orderId);
            //var user = await _context.Users.FirstOrDefaultAsync(u=>u.DriverProfile.Id == driverId);
            //if (driverId == 0 || user == null) return;

            await _channelWriter.WriteAsync(driverRequest.OrderId);

            //await _hubContext.Clients.User(user.Id.ToString()).NewOrder(driverRequest);
        }

        public async Task<(bool, int?)> CreateNewOrderAsync(OrderRequest orderRequest)
        {
            
            var newOrder = new Order
            {
                ClientId = orderRequest.ClientId,
                StatusId = 1,
                TariffId = orderRequest.TariffId,
                OtkudaAddress = orderRequest.AddressOtkuda.Address,
                KudaAddress = orderRequest.AddressKuda.Address,
                PaymentMethodId= orderRequest.PaymentMethodId,
                PaymentAmount = orderRequest.PaymentAmount,
                CreatedAt = DateTime.UtcNow,
            };
            try
            {
                await _context.Orders.AddAsync( newOrder );
                await _context.SaveChangesAsync();

            }
            catch ( Exception ex )
            {
                return (false, null);
            }
            var order = await _context.Orders.Include(p=>p.PaymentMethod).Include(t=>t.Tariff).ThenInclude(c=>c.Class).Include(c=>c.Client).ThenInclude(u=>u.User).FirstOrDefaultAsync(o => o.Id == newOrder.Id);
            var client = order.Client;


            await SendDriversNewOrder(orderRequest, order.Id, 
               client.User.FirstName, order.PaymentMethod.Name, client.Rating, order.Tariff.Class.Name);

            return (true, order.Id);
        }


        public async Task CancelOrderAsync(int orderId)
        {
            var order = await _context.Orders.FirstOrDefaultAsync(o=>o.Id == orderId);
            if (order != null)
            {
                order.CancelledAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }
            await _hubContext.Clients.Group($"order:{orderId}").CancelOrder(orderId);
            //await _hubContext.Groups.RemoveFromGroupAsync();
        }

        public async Task TakeOrderAsync(int orderId, int driverId)
        {
            var order = await _context.Orders.FirstOrDefaultAsync(o=>o.Id == orderId);
            order.DriverId = driverId;
            await _context.SaveChangesAsync();
            _cache.TryGetValue($"order:{order.Id}", out var orderRequest);
            //await _hubContext.Clients.Client
        }

        public async Task<List<OrderDTO>> GetAllMyOrdersAsync(int userId, int roleId)
        {
            var allOrdersDTO = await _context.Orders.Include(c => c.Client).Include(t=>t.Tariff).ThenInclude(c=>c.Class)
                .Include(s=>s.Status).Where(a =>  userId == a.Client.UserId ||( a.Driver != null && userId == a.Driver.UserId)   ).Select(
                o => new OrderDTO
                {
                    Client = null,
                    Status = o.Status.Name,
                    Tariff = new TariffDTO
                    {
                        TariffId = o.Tariff.Id,
                        ClassId = o.Tariff.ClassId,
                        ClassName = o.Tariff.Class.Name,
                        ClassPathVehicle = o.Tariff.Class.PathVehicleClass,
                        BasePrice = o.Tariff.BasePrice,
                        TotalPrice = 0,
                        PricePerKm = o.Tariff.PricePerKm,
                        PricePerMinute = o.Tariff.PricePerMinute,
                        ValidFrom = o.Tariff.ValidFrom,
                    },
                    PaymentAmount = o.PaymentAmount,
                    OtkudaAddress = o.OtkudaAddress,
                    KudaAddress = o.KudaAddress,
                    CreatedAt = o.CreatedAt,
                    CancelledAt = o.CancelledAt,
                }
                ).OrderByDescending(o=>o.CreatedAt).ToListAsync();
            return allOrdersDTO;
        }
    }
}
