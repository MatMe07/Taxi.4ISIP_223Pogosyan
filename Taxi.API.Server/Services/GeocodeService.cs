using dotenv.net;
using Microsoft.Extensions.Caching.Memory;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Taxi.Core.Models.Map;

namespace Taxi.API.Server.Services
{
    public class GeocodeService
    {
        private string GeocodeApiKey = "";

        private string GeocodeUrl;
        private string GeoSuggestUrl;
        private static readonly TimeSpan CacheExpiration = TimeSpan.FromHours(24);


        private readonly HttpClient _http;
        private readonly IMemoryCache _cache;

        public GeocodeService(HttpClient http, IMemoryCache memoryCache)
        {
            _http = http;
            _cache = memoryCache;

            GeocodeUrl = Environment.GetEnvironmentVariable("GeocodeUrl");
            GeocodeApiKey = Environment.GetEnvironmentVariable("GeocodeApiKey");
            GeoSuggestUrl = Environment.GetEnvironmentVariable("GeoSuggestUrl");
        }
        public async Task<RoutePoint?> GeocodeAsync(string address, string? uri)
        {

            if (string.IsNullOrWhiteSpace(address))
                return null;

            if (_cache.TryGetValue(address.ToLowerInvariant(), out RoutePoint cachedResult))
            {
                Debug.WriteLine("[GeocodeAsync:server]Использовал кэш");
                return cachedResult;
            }
            string url = "";
            if (string.IsNullOrWhiteSpace(uri))
            {
                url = GeocodeUrl + "?apikey=" + GeocodeApiKey + "&geocode=" + Uri.EscapeDataString(address) + "&format=json&results=1";

            }
            else
            {
                 url = GeocodeUrl + "?apikey=" + GeocodeApiKey + "&uri=" + Uri.EscapeDataString(uri) + "&format=json&results=1";

            }
            //string url = GeocodeUrl + "?apikey=" + GeocodeApiKey + "&geocode=" + Uri.EscapeDataString(address) + "&format=json&results=1";
            using (HttpResponseMessage response = await _http.GetAsync(url))
            using (JsonDocument doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync()))
            {
                Debug.WriteLine((int)response.StatusCode);

                if (!response.IsSuccessStatusCode)
                    throw new InvalidOperationException("Геокодер: HTTP " + (int)response.StatusCode);

                JsonElement members = doc.RootElement.GetProperty("response").GetProperty("GeoObjectCollection").GetProperty("featureMember");
                if (members.GetArrayLength() == 0)
                    return null;

                JsonElement obj = members[0].GetProperty("GeoObject");
                Debug.WriteLine(obj);
                string addressName = obj.GetProperty("name").ToString();

                string[] pos = obj.GetProperty("Point").GetProperty("pos").GetString().Split(' ');

                var result = new RoutePoint
                {
                    Lat = double.Parse(pos[1], CultureInfo.InvariantCulture), 
                    Lon = double.Parse(pos[0], CultureInfo.InvariantCulture),
                    Address = addressName
                };
                _cache.Set(
                    key: addressName.ToLowerInvariant(),
                    value: result,
                    new MemoryCacheEntryOptions
                    {
                        Size = 1,
                        SlidingExpiration = CacheExpiration
                    }
                );
                Debug.WriteLine($"[GeocodeAsync:server]Кэшировал - {result}");

                return result;
            }
        }
        //public async Task<RoutePoint> GeocodeAsync(List<double> address_coord)
        //{

        //    if (address_coord == null || address_coord.Count == 0)
        //        return null;

        //    string address_coordJSON = JsonSerializer.Serialize(address_coord);

        //    if (_cache.TryGet(address_coordJSON.ToLowerInvariant(), out RoutePoint cachedResult))
        //    {
        //        Debug.WriteLine("Использовал кэш");
        //        return cachedResult;
        //    }

        //    string url = GeocodeUrl + "?apikey=" + GeocodeApiKey + "&geocode=" + Uri.EscapeDataString(address_coordJSON) + "&format=json&results=1";

        //    using (HttpResponseMessage response = await _http.GetAsync(url))
        //    using (JsonDocument doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync()))
        //    {
        //        Debug.WriteLine((int)response.StatusCode);

        //        if (!response.IsSuccessStatusCode)
        //            throw new InvalidOperationException("Геокодер: HTTP " + (int)response.StatusCode);

        //        JsonElement members = doc.RootElement.GetProperty("response").GetProperty("GeoObjectCollection").GetProperty("featureMember");
        //        if (members.GetArrayLength() == 0)
        //            return null;

        //        JsonElement obj = members[0].GetProperty("GeoObject");
        //        string[] pos = obj.GetProperty("Point").GetProperty("pos").GetString().Split(' ');

        //        var result = new RoutePoint
        //        {
        //            Lat = double.Parse(pos[1], CultureInfo.InvariantCulture),
        //            Lon = double.Parse(pos[0], CultureInfo.InvariantCulture),
        //            Address = address
        //        };
        //        _cache.Set(
        //            key: address.ToLowerInvariant(),
        //            value: result,
        //            CacheExpiration
        //        );
        //        Debug.WriteLine($"Кэшировал - {result}");

        //        return result;
        //    }
        //}

    }
}
