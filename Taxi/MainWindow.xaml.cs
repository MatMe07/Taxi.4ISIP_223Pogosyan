using Microsoft.Web.WebView2.Core;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows;
using Windows.Devices.Geolocation;


namespace Taxi
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        static HttpClient httpClient = new HttpClient();
        string token = "809be99a95fa7638881e09e8f6c4220e6e9cfd43";
        private const string URL = "https://suggestions.dadata.ru/suggestions/api/4_1/rs/suggest/address";

        private const string GeocodeApiKey = "5a39211b-dd9d-482d-abf7-95a52bd60110";
        private const string GeocodeUrl = "https://geocode-maps.yandex.ru/1.x/";

        // Ключ должен иметь права на маршрутизацию (api.routing.yandex.net).
        // Текущие ключи выше маршрутизатор отклоняет с "Apikey rejected."
        private const string RoutingApiKey = "322b9ad7-9ea6-44db-b45e-ff31efa59d89";
        private const string RoutingUrl = "https://api.routing.yandex.net/v1/route/";
        // mode: driving/truck/walking/transit/bicycle/scooter (auto здесь не принимается).
        private const string RoutingMode = "driving";

        private const string DefaultFromAddress = "Москва, Льва Толстого, 16";
        private const string DefaultToAddress = "Москва, Льва Толстого, 10";
        private const double DeliveryTariff = 20;
        private const double MinimumCost = 500;

        // Не экранируем не-ASCII символы и одинарные кавычки: скрипт уходит
        // в ExecuteScriptAsync, а не в inline-JS внутри HTML.
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public class RoutePoint
        {
            public double Lat { get; set; }
            public double Lon { get; set; }
            public string Address { get; set; }
        }

        /// <summary>
        /// Ответ api.routing.yandex.net/v1/route.
        /// Итоговых distance/duration на верхнем уровне нет - они только в шагах,
        /// поэтому суммируются. Геометрия приходит готовыми точками [широта, долгота].
        /// </summary>
        public class RouteInfo
        {
            public double DistanceMeters { get; set; }
            public double DurationSeconds { get; set; }
            public List<double[]> Coordinates { get; set; } = new List<double[]>();
        }

        // В MainWindow
        private RoutePoint _from;
        private RoutePoint _to;

        public MainWindow()
        {
            InitializeComponent();
            _from = new RoutePoint();
            _to = new RoutePoint();
            Loaded += MainWindow_Loaded;
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await MyWebView.EnsureCoreWebView2Async(null);
            MyWebView.WebMessageReceived += WebView_WebMessageReceived;

            string htmlPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "map.html");
            Console.WriteLine(htmlPath);

            // file:// из строки с обратными слэшами ломает загрузку локального файла.
            MyWebView.CoreWebView2.Navigate(new Uri(htmlPath).AbsoluteUri);
        }

        private async void WebView_WebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                using (JsonDocument doc = JsonDocument.Parse(e.TryGetWebMessageAsString()))
                {
                    JsonElement root = doc.RootElement;

                    if (!root.TryGetProperty("type", out JsonElement typeElement))
                        return;

                    switch (typeElement.GetString())
                    {
                        // Карта загрузилась - ставим точку "Откуда" по умолчанию.
                        case "ready":
                            await SetDefaultFromAsync();
                            break;

                        case "destinationSelected":
                            await SelectKudaAsync(root.GetProperty("address").GetString());
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка обработки сообщения из карты: " + ex);
            }
        }

        /// <summary>
        /// Вызывает функцию в map.html. Все аргументы сериализуются в JSON,
        /// поэтому числа всегда с точкой, а кавычки в адресе не ломают скрипт.
        /// </summary>
        private Task<string> CallJsAsync(string function, params object[] args)
        {
            if (MyWebView.CoreWebView2 == null)
                return Task.FromResult<string>(null);

            string jsArgs = string.Join(",", args.Select(ToJsArgument));
            return MyWebView.CoreWebView2.ExecuteScriptAsync($"{function}({jsArgs})");
        }

        private static string ToJsArgument(object value)
        {
            if (value is double d)
                return d.ToString("R", CultureInfo.InvariantCulture);

            return JsonSerializer.Serialize(value, JsonOptions);
        }

        private async Task ShowNoticeAsync(string message)
        {
            await CallJsAsync("showNotice", message ?? string.Empty);
        }

        private async Task<Geoposition> GetLocationAsync()
        {
            var geolocator = new Geolocator();
            geolocator.DesiredAccuracyInMeters = 50;
            return await geolocator.GetGeopositionAsync();
        }

        private static bool IsValidPoint(RoutePoint point)
        {
            return point != null && (point.Lat != 0 || point.Lon != 0);
        }

        private async Task<RoutePoint> GeocodeAsync(string address)
        {
            if (string.IsNullOrWhiteSpace(address))
                return null;

            string url = GeocodeUrl
                + "?apikey=" + GeocodeApiKey
                + "&geocode=" + Uri.EscapeDataString(address)
                + "&format=json&results=1";

            using (HttpResponseMessage response = await httpClient.GetAsync(url))
            using (JsonDocument doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync()))
            {
                Console.WriteLine((int)response.StatusCode);

                if (!response.IsSuccessStatusCode)
                    throw new InvalidOperationException("Геокодер: HTTP " + (int)response.StatusCode);

                JsonElement members = doc.RootElement
                    .GetProperty("response")
                    .GetProperty("GeoObjectCollection")
                    .GetProperty("featureMember");

                if (members.GetArrayLength() == 0)
                    return null;

                JsonElement obj = members[0].GetProperty("GeoObject");
                string[] pos = obj.GetProperty("Point").GetProperty("pos").GetString().Split(' ');

                // Яндекс отдаёт "долгота широта", ymaps ждёт [широта, долгота].
                return new RoutePoint
                {
                    Lat = double.Parse(pos[1], CultureInfo.InvariantCulture),
                    Lon = double.Parse(pos[0], CultureInfo.InvariantCulture),
                    Address = address
                };
            }
        }
        private async Task<RouteInfo> GetRouteAsync(RoutePoint from, RoutePoint to, string mode = RoutingMode)
        {
            if (!IsValidPoint(from) || !IsValidPoint(to))
                throw new ArgumentException("Не заданы обе точки маршрута");

            string waypoints = string.Join("|", FormatCoord(from), FormatCoord(to));

            string url = RoutingUrl
                + "?apikey=" + Uri.EscapeDataString(RoutingApiKey)
                + "&waypoints=" + Uri.EscapeDataString(waypoints)
                + "&mode=" + Uri.EscapeDataString(mode);

            Console.WriteLine("Routing: " + url.Replace(RoutingApiKey, "***"));

            using (HttpResponseMessage response = await httpClient.GetAsync(url))
            using (JsonDocument doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync()))
            {
                JsonElement root = doc.RootElement;

                // Яндекс отдаёт HTTP 200 даже при ошибке: {"errors":["..."]}
                if (root.TryGetProperty("errors", out JsonElement errors))
                    throw new InvalidOperationException(
                        string.Join("; ", errors.EnumerateArray().Select(e => e.GetString())));

                if (!response.IsSuccessStatusCode)
                    throw new InvalidOperationException("Маршрутизация: HTTP " + (int)response.StatusCode);

                if (!root.TryGetProperty("route", out JsonElement route) ||
                    !route.TryGetProperty("legs", out JsonElement legs))
                    throw new InvalidOperationException("Маршрут не найден");
                
                if (root.TryGetProperty("traffic_type", out JsonElement traffic))
                    Console.WriteLine("traffic_type: " + traffic.GetString());

                // В v1 итогов нет: длину и время считаем по шагам.
                var info = new RouteInfo();
                var list_arr = legs[0];
                var points2 = list_arr.GetProperty("steps").ToString();
                // Шаги разбираем в RouteSegment, а не вручную по JsonElement.
                List<RouteSegment> segments =
                    JsonSerializer.Deserialize<List<RouteSegment>>(points2);

                foreach (RouteSegment step in segments)
                {
                    info.DistanceMeters += step.Length;
                    info.DurationSeconds += step.Duration;

                    if (step.Polyline?.Points == null)
                        continue;

                    // Геометрия уже готовая, в отличие от v2. Начало каждого шага
                    // повторяет конец предыдущего - такой дубль пропускаем.
                    // Сравниваем только с последней точкой: та же координата
                    // может встретиться позже по маршруту, например на развязке.
                    foreach (List<double> point in step.Polyline.Points)
                    {
                        if (point.Count < 2)
                            continue;

                        double lat = point[0];
                        double lon = point[1];

                        int last = info.Coordinates.Count - 1;
                        if (last >= 0 &&
                            info.Coordinates[last][0] == lat &&
                            info.Coordinates[last][1] == lon)
                            continue;

                        info.Coordinates.Add(new[] { lat, lon });
                    }
                }


                if (info.Coordinates.Count < 2)
                    throw new InvalidOperationException("API не вернул геометрию маршрута");
                Console.WriteLine(
                    $"Маршрут: {info.DistanceMeters} м, {info.DurationSeconds} с, точек геометрии: {info.Coordinates.Count}");

                return info;
            }
        }

        public class Polyline
            {
                [JsonPropertyName("points")]
                public List<List<double>> Points { get; set; }
            }

            public class RouteSegment
            {
                [JsonPropertyName("length")]
                public double Length { get; set; }

                [JsonPropertyName("duration")]
                public double Duration { get; set; }

                [JsonPropertyName("mode")]
                public string Mode { get; set; }

                [JsonPropertyName("waiting_duration")]
                public double WaitingDuration { get; set; }

                [JsonPropertyName("polyline")]
                public Polyline Polyline { get; set; }
        }


        private static string FormatCoord(RoutePoint point)
        {
            return point.Lat.ToString("R", CultureInfo.InvariantCulture)
                + "," + point.Lon.ToString("R", CultureInfo.InvariantCulture);
        }

        private static double Calculate(double routeLengthKm)
        {
            return Math.Max(routeLengthKm * DeliveryTariff, MinimumCost);
        }

        private Task SetPointAsync(string which, RoutePoint point)
        {
            if (which == "from")
                _from = point;
            else
                _to = point;

            return CallJsAsync("setPoint", which, point.Lat, point.Lon, point.Address);
        }

        private async Task SetDefaultFromAsync()
        {
            await SetDefaultPointAsync("from", DefaultFromAddress);
            await SetDefaultPointAsync("to", DefaultToAddress);

            // Обе точки заданы сразу - имеет смысл показать маршрут.
            await UpdateRouteAsync();
        }

        private async Task SetDefaultPointAsync(string which, string address)
        {
            try
            {
                RoutePoint point = await GeocodeAsync(address);
                if (point == null)
                {
                    Console.WriteLine("Точка по умолчанию не найдена: " + address);
                    return;
                }

                await SetPointAsync(which, point);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка геокодера: " + ex);
            }
        }

        private async Task UpdateRouteAsync()
        {
            if (!IsValidPoint(_from) || !IsValidPoint(_to))
            {
                await ShowNoticeAsync("Сначала выберите обе точки");
                return;
            }

            try
            {
                RouteInfo route = await GetRouteAsync(_from, _to);
                double price = Calculate(route.DistanceMeters / 1000.0);

                await CallJsAsync("showRoute",
                    route.Coordinates,
                    new[] { _from.Lat, _from.Lon },
                    new[] { _to.Lat, _to.Lon },
                    route.DistanceMeters,
                    route.DurationSeconds,
                    price);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка маршрутизации: " + ex);
                await ShowNoticeAsync(ex.Message);
            }
        }

        private async void Button_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var pos = await GetLocationAsync();
                double lat = pos.Coordinate.Point.Position.Latitude;
                double lon = pos.Coordinate.Point.Position.Longitude;

                // Геолокатор иногда отдаёт 0,0 вместо ошибки.
                if (lat == 0 && lon == 0)
                {
                    await ShowNoticeAsync("Местоположение недоступно");
                    return;
                }

                await SetPointAsync("from", new RoutePoint
                {
                    Lat = lat,
                    Lon = lon,
                    Address = "Моё местоположение"
                });

                await UpdateRouteAsync();
            }
            catch (Exception ex)
            {
                await ShowNoticeAsync("Не удалось определить местоположение: " + ex.Message);
            }
        }

        private async Task SelectKudaAsync(string address)
        {
            try
            {
                RoutePoint point = await GeocodeAsync(address);
                if (point == null)
                {
                    await ShowNoticeAsync("Адрес не найден");
                    return;
                }

                await SetPointAsync("to", point);
                await UpdateRouteAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка геокодера: " + ex);
                await ShowNoticeAsync("Ошибка геокодера: " + ex.Message);
            }
        }

        public async Task PoiskAsync()
        {
            var body = new { query = "москва хабар" };

            var request = new HttpRequestMessage(HttpMethod.Post, URL)
            {
                Content = new StringContent(
                    JsonSerializer.Serialize(body),
                    Encoding.UTF8,
                    "application/json")
            };
            request.Headers.TryAddWithoutValidation("Accept", "application/json");
            request.Headers.TryAddWithoutValidation("Authorization", "Token " + token);

            var response = await httpClient.SendAsync(request);
            string responseText = await response.Content.ReadAsStringAsync();

            Console.WriteLine((int)response.StatusCode);
            Console.WriteLine(responseText);
        }
    }
}