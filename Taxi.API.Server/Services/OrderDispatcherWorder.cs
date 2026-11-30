
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Caching.Memory;
using System.Diagnostics;
using System.Threading.Channels;
using Taxi.API.Server.Hubs;
using Taxi.API.Server.Models;
using Taxi.Core.Models.Order;

namespace Taxi.API.Server.Services
{
    public class OrderDispatcherWorder : BackgroundService
    {
        private readonly ChannelReader<GetDriverRequest> _channelReader;
        private readonly TaxiBaseContext _context;
        private readonly IHubContext<RideHub> _hubContext;
        private readonly IMemoryCache _cache;

        public OrderDispatcherWorder(Channel<GetDriverRequest> channel, TaxiBaseContext taxiBaseContext, IHubContext<RideHub> hubContext, MemoryCache cache)
        {
            _channelReader = channel;
            _context = taxiBaseContext;
            _hubContext = hubContext;
        }
        public int GetFreeDriver(int orderId)
        {
            var cacheKey = $"CancelingDrivers:{orderId}";

            //var driverIds =  _context.DriverProfiles.Where(dr=>dr.Orders.Select(o=>o.Poezdkas.Where(p=>p.FinishedAt != null)).Count() == 0).OrderBy(dr=>dr.Rating).Select(dr=>dr.Id).ToList();
            var driverIds = _context.DriverProfiles.Where(
                dr => dr.IsActive
                && dr.Waybills.Any(w => w.ReturnTime == null && w.StartedAt.AddHours(24) > DateTime.UtcNow)
                && !dr.Orders.Any(o => o.Poezdkas.Any(p => p.FinishedAt == null) || o.StatusId == 2 || o.StatusId == 3)
            ).OrderByDescending(dr => dr.Rating).Select(dr => dr.Id).ToList();

            _cache.TryGetValue(cacheKey, out List<int>? cancelingDrivers);

            var driverIdWithoutCanceling = driverIds.Except(cancelingDrivers ?? []);
            foreach (var item in driverIdWithoutCanceling) Debug.WriteLine(item);
            if (driverIdWithoutCanceling.Any())
            {
                return driverIdWithoutCanceling.First();
            }
            if (driverIds.Count != 0)
            {

                return driverIds.First();
            }
            else return 0;
        }


        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await foreach (var order in _channelReader.ReadAllAsync(stoppingToken))
            {
                await DispatchOrderAsync(order, stoppingToken);
            }

        }

        private async Task DispatchOrderAsync(GetDriverRequest orderRequest, CancellationToken stoppingToken)
        {

        }
    }
}
