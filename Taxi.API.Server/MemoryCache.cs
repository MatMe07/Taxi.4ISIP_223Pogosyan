using Microsoft.Extensions.Caching.Memory;
using Microsoft.Web.WebView2.Core;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Permissions;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Taxi
{

    public class CacheEntry
    {
        public string Key { get; set; } = "";
        public JsonElement Value { get; set; }
        public DateTimeOffset? ExpiresAt { get; set; }
    }
    public enum DriverStatus
    {
        Free,
        Busy,
        Offered
    }
    public record DriverState(int UserId, DriverStatus Status, DateTimeOffset UpdateAt, int? OfferOrderId = null, DateTimeOffset? OfferExpiresAt =null, DateTimeOffset? WaybillEndsAt = null);
    public class MemoryCache(IMemoryCache memoryCache)
    {
        private readonly IMemoryCache _cache = memoryCache;
        public readonly ConcurrentDictionary<int, DriverState> _activeDriversIds = new();


        public bool TryGet<TItem>(string key, out TItem item)
        {
            if (_cache.TryGetValue(key, out var value) && value is TItem typed)
            {
                item = typed;
                return true;
            }
            item = default;
            return false;
        }

        public void Set<TItem>(string key, TItem value, TimeSpan? ttl = null)
        {
            var opts = new MemoryCacheEntryOptions { Size = 1 };
            if (ttl is not null) opts.AbsoluteExpirationRelativeToNow= ttl;
            _cache.Set(key, value, opts);
        }

    }

}
