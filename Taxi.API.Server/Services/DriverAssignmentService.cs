using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration.UserSecrets;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading;
using Taxi.API.Server.Models;
using Taxi.Core.Models.Order;

namespace Taxi.API.Server.Services
{
    public class DriverAssignmentService(MemoryCache cache, IMemoryCache memoryCache, TaxiBaseContext context) : BaseService(context)
    {
        public readonly MemoryCache _cache = cache;
        public readonly IMemoryCache _memoryCache = memoryCache;

        public async Task<int> GetFreeDriver(int orderId, string tarriffName)
        {
            //var cacheKey = $"CancelingDrivers:{orderId}";

            //var driverIds =  _context.DriverProfiles.Where(dr=>dr.Orders.Select(o=>o.Poezdkas.Where(p=>p.FinishedAt != null)).Count() == 0).OrderBy(dr=>dr.Rating).Select(dr=>dr.Id).ToList();
            var activeDrivers = _cache._activeDriversIds.Values.Where(d => d.Status == DriverStatus.Free && d.UpdateAt >= DateTimeOffset.UtcNow - TimeSpan.FromSeconds(10));

            var activeUserIds = activeDrivers.Select(a => a.UserId).ToList();

            //var driverIds = _context.DriverProfiles.Where(
            //    dr => dr.IsActive
            //    && dr.Waybills.Any(w => w.ReturnTime == null && w.StartedAt.AddHours(24) > DateTime.UtcNow)
            //    && !dr.Orders.Any(o => o.Poezdkas.Any(p => p.FinishedAt == null) || o.StatusId == 2 || o.StatusId == 3)
            //).OrderByDescending(dr => dr.Rating).Select(dr => dr.Id).ToList();
            var userIds = await _context.DriverProfiles.Include(w=>w.Waybills).ThenInclude(c=>c.Vehicle).ThenInclude(c=>c.Class).Where(d => activeUserIds.Contains(d.UserId)
            && d.Waybills.FirstOrDefault(w => w.ReturnTime == null).Vehicle.Class.Name == tarriffName
            ).OrderByDescending(d => d.Rating).Select(d => d.UserId).ToListAsync();

            var skippedDrivers = GetSkippedDrivers(orderId);
            var NotskippedDrivers = GetSkippedDrivers(orderId, 0);

            //_cache.TryGetValue(cacheKey, out List<int>? cancelingDrivers);

            var driverIdWithoutCanceling = userIds.Except(skippedDrivers).Except(NotskippedDrivers);
            Debug.WriteLine("------------------------------------");
            foreach (var item in skippedDrivers.ToList()) Debug.WriteLine(item);
            Debug.WriteLine("------------------------------------");
            if (driverIdWithoutCanceling.Any())
            {
                return driverIdWithoutCanceling.First();
            }

            Debug.WriteLine("ИЩЕМ ИЗ НЕУСПЕВШИХ");

            driverIdWithoutCanceling = userIds.Except(skippedDrivers);

            return driverIdWithoutCanceling.Any() ? driverIdWithoutCanceling.First() : 0;
        }

        public async Task<int?> FindAndLockDriver(int orderId, string tarriffName)
        {
            int userId;

            userId = await GetFreeDriver(orderId, tarriffName);

            if (userId == 0) return null;

            if (_cache._activeDriversIds.TryGetValue(userId, out var driverState) && driverState.Status != DriverStatus.Free) return null;
            SetOfferDriverStatus(userId, orderId);

            return userId;

            //_activeDriversIds.TryGetValue(userId, out var driverState);

            //if (!_cache.TryGetValue(Cachkey, out _)) return null;
            //_cache.Set($"driver:offer:{driverID}", orderId, TimeSpan.FromSeconds(5));
        }


        public void RemoveStatusDriver(int userId)
        {
            _cache._activeDriversIds.TryRemove(userId, out _);
        }

        public void SetDriverSkippedOrder(int orderId, int userId, byte isSkipDriver)
        {
            string key = $"order:skipped:{orderId}";
            //SetDriverStatus(userId, DriverStatus.Offered);
            _memoryCache.TryGetValue($"order:{orderId}", out GetDriverRequest? driverRequest);
            TimeSpan ttl = TimeSpan.FromHours(1); 
            if (driverRequest != null)
                ttl = TimeSpan.FromSeconds(driverRequest.orderRequest.RouteInfo.DurationSeconds) + TimeSpan.FromHours(1);

            var skippedDrivers = _memoryCache.GetOrCreate(key, entry => new ConcurrentDictionary<int, byte>(),
                new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = ttl, Size = 1});
             
            skippedDrivers.AddOrUpdate(userId, _ => isSkipDriver,
                (_, oldValue) => oldValue == 1 ? (byte)1 : isSkipDriver);
            TryClearOfferDriverStatus(orderId, userId);

        }


        public IEnumerable<int> GetSkippedDrivers(int orderId, byte isDriverSkip = 1)
        {
            if (_memoryCache.TryGetValue<ConcurrentDictionary<int, byte>>($"order:skipped:{orderId}", out var skippedDrivers) && skippedDrivers != null)
            {
                //Debug.WriteLine("------------------------------------");
                //foreach (var item in skippedDrivers) Debug.WriteLine(item);
                //Debug.WriteLine("------------------------------------");
                //if (isDriverSkip == 1)
                //{
                //    return skippedDrivers.Keys.ToList();
                //}
                return skippedDrivers.Where(v=>v.Value == isDriverSkip).Select(v=>v.Key).ToList();
            }
            return [];
        }



        public void UpdateStatusDriver(int userId)
        {
            _cache._activeDriversIds.AddOrUpdate(userId,
                drivStatus => new DriverState(userId, DriverStatus.Free, DateTimeOffset.UtcNow),
                (drivStatus, oldValue) => oldValue with { UpdateAt = DateTimeOffset.UtcNow }
                );
            _cache._activeDriversIds.TryGetValue(userId, out var driver);
            Debug.WriteLine($"{userId}: {driver.Status} | endWaybillAt: {driver.WaybillEndsAt}");
        }
        public void SetDriverStatus(int userId, DateTimeOffset endsAt)
        {
            _cache._activeDriversIds.AddOrUpdate(userId,
                _ => new DriverState(userId, DriverStatus.Free, DateTimeOffset.UtcNow, WaybillEndsAt: endsAt),
                (_, oldValue) => oldValue with { WaybillEndsAt = endsAt }
                );
        }
        public void SetDriverStatus(int userId, DriverStatus status)
        {
            _cache._activeDriversIds.AddOrUpdate(userId,
                drivStatus => new DriverState(userId, status, DateTimeOffset.UtcNow),
                (drivStatus, oldValue) => oldValue with { Status=status }
                );
        }
        public void SetOfferDriverStatus(int userId, int orderId)
        {
            _cache._activeDriversIds.AddOrUpdate(userId,
                _ => new DriverState(userId, DriverStatus.Offered, DateTimeOffset.UtcNow, orderId, DateTimeOffset.UtcNow.AddSeconds(6)),
                (_, oldValue) => oldValue with { Status = DriverStatus.Offered, OfferOrderId = orderId, OfferExpiresAt = DateTimeOffset.UtcNow.AddSeconds(6) }
                );
        }
        public bool TryClearOfferDriverStatus(int orderId,int userId)
        {
            if (!_cache._activeDriversIds.TryGetValue(userId, out var current)) return false;
            if (current.Status != DriverStatus.Offered || current.OfferOrderId != orderId)
                return false;
            var next = current with
            {
                Status = DriverStatus.Free,
                UpdateAt = DateTimeOffset.UtcNow,
                OfferOrderId = null,
                OfferExpiresAt = null
            };
            return _cache._activeDriversIds.TryUpdate(userId, next, current);
            //_cache._activeDriversIds.AddOrUpdate(userId,
                //drivStatus => new DriverState(userId, DriverStatus.Free, DateTimeOffset.UtcNow),
                //(drivStatus, oldValue) => oldValue with {Status = DriverStatus.Free, OfferOrderId = null, OfferExpiresAt = null }
                //);
        }

    }
}
