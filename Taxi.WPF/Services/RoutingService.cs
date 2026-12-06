using dotenv.net;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Policy;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Taxi.Core.Models.Map;
using Taxi.WPF.Services.Interfaces;

namespace Taxi.WPF.Services
{
    public class RoutingService : IRoutingService
    {
        static HttpClient httpClient;

        private const string RoutingMode = "driving";
        private readonly WpfMemoryCache _cache;
        private static readonly TimeSpan CacheExpiration = TimeSpan.FromHours(24);


        public RoutingService(HttpClient http)
        {
            //DotEnv.Load()
            httpClient = http;
            _cache = AppCache.Cache;
        }

        private async Task<RouteInfo> GetRouteInfoAsync(RoutePoint from,
            RoutePoint to,
            string mode = RoutingMode,
            bool useMapbox = false)
        {
            string url = $"/getRoute?from_Lat={from.Lon.ToString(CultureInfo.InvariantCulture)}&from_Lon={from.Lat.ToString(CultureInfo.InvariantCulture)}&from_Address={from.Address}&" +
                $"to_Lat={to.Lon.ToString(CultureInfo.InvariantCulture)}&to_Lon={to.Lat.ToString(CultureInfo.InvariantCulture)}&to_Address={to.Address}&mode={mode}&useMapbox={useMapbox}";
            RouteRequest route = new RouteRequest
            {
                    from= from,
                    to= to,
                    useMapbox= useMapbox,
            };
            var response = await httpClient.PostAsJsonAsync("api/geo/GetRoute", route);
            var result = await response.Content.ReadFromJsonAsync<RouteInfo>();
            return result;
        }


        public async Task<RouteInfo> GetRouteAsync(
            RoutePoint from,
            RoutePoint to,
            string mode = RoutingMode,
            bool useMapbox = false)
        {
            if (!IsValidPoint(from) || !IsValidPoint(to))
                throw new ArgumentException("Не заданы обе точки маршрута");

            //string waypoints = string.Join("|", FormatCoord(from), FormatCoord(to));
            string cacheKey = string.Create(CultureInfo.InvariantCulture, $"route:{from.Lat:0.#####},{from.Lon:0.#####}|{to.Lat:0.#####},{to.Lon:0.#####}");


            if (_cache.TryGet(cacheKey, out RouteInfo cachedResult))
            {
                Debug.WriteLine($"[GetRouteAsync:wpf]Использовал кэш {cacheKey}");
                return cachedResult;
            }

            RouteInfo info = await GetRouteInfoAsync(from, to, mode, useMapbox);

            _cache.Set(
                key: cacheKey,
                value: info,
                CacheExpiration
            );

            Debug.WriteLine($"[GetRouteAsync:wpf]Кэшировал - {info}");
            Debug.WriteLine(
                $"Маршрут: {info.DistanceMeters} м, {info.DurationSeconds} с, точек геометрии: {info.Coordinates.Count}");

            return info;
        }

        public static bool IsValidPoint(RoutePoint point)
        {
            return point != null && (point.Lat != 0 || point.Lon != 0);
        }


        public static string FormatCoord(RoutePoint point)
        {
            return point.Lat.ToString(CultureInfo.InvariantCulture) + "," + point.Lon.ToString(CultureInfo.InvariantCulture);
        }

    }
}
