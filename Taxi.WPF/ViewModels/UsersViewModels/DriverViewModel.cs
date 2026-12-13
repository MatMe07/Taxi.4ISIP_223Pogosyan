using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using Taxi.Core.Models.Map;
using Taxi.Core.Models.Order;
using Taxi.Core.SharedHub;
using Taxi.src.Taxi.Map.Helpers;
using Taxi.WPF.Models;
using Taxi.WPF.Services;
using Taxi.WPF.Services.HubServices;
using Windows.ApplicationModel.Activation;

namespace Taxi.WPF.ViewModels.UsersViewModels
{
    public class DriverViewModel : ViewModelBase, IDriverContract
    {
        private readonly RideHubService hubConnect;
        private readonly PoezdkaService poezdkaService;
        private readonly GeocodeService geocodeService;
        private readonly ProfileService profileService;
        //private readonly OrderService orderService;

        private readonly RoutingService routingService;
        private RoutePoint _driverAddress = new();
        private RouteInfo _routeInfoDriverToPoint = new();
        private GetDriverRequest? _request;
        private string TypeRoute;

        public Action<string, object> CallJsAsync { get; set; }

        public DriverViewModel(GeocodeService _geocodeService, ProfileService _profileService, RoutingService _routingService, RideHubService hubConnect, PoezdkaService poezdkaService)
        {
            this.hubConnect = hubConnect;
            this.poezdkaService = poezdkaService;
            geocodeService = _geocodeService;
            routingService = _routingService;
            profileService = _profileService;
            //this.orderService = orderService;
            AppSettings.Instance.PropertyChanged += OnAppSettingsChanged;

            TypeRoute = Environment.GetEnvironmentVariable("TypeRoute") ?? "";


            hubConnect.BindingAllMethodsInInterface<IDriverContract>(this);
            hubConnect.BindingAllMethodsInInterface<IGeneralContract>(this);
            //hubConnect.ConnectionClosed += OnHubConnectionClosed;

        }

        private void OnAppSettingsChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(AppSettings.Instance.Theme))
            {
                CallJsAsync("changeTheme", new { AppSettings.Instance.Theme });
            }
        }

        //public async Task NewOrder(int )



        public async Task WebMessage(JsonElement root)
        {
            if (!root.TryGetProperty("type", out JsonElement typeElement))
                return;

            switch (typeElement.GetString())
            {
                case "ready":
                    {

                        await SentDefaultSettings();
                        break;
                    }
                case "TryToOnline":
                    var response = await poezdkaService.TryToConnectAsync();
                    Debug.WriteLine(response);
                    CallJsAsync("tryToOnline", response);
                    break;
                case "driverAddressCoord":
                    {
                        await SelectPointAsync(root.GetProperty("address_coord").Deserialize<List<double>>() ?? [], "", IsCoord: true);
                        break;
                    }
                case "driverToOnline":
                    {

                        if (bool.TryParse( root.GetProperty("status").GetString(), out bool status))
                        {
                            //Debug.WriteLine(status);

                            try
                            {
                                if (status)
                                {
                                    await hubConnect.StartAsync(isDriver: true);
                                }
                                else
                                {
                                     await hubConnect.DisconnectAsync();
                                }
                            }
                            catch (Exception ex)
                            {
                                Debug.WriteLine($"Ошибка подключения к серверу: {ex.Message}");
                            }

                        }
                        break;
                    }
                case "takeOrder":
                    {
                        if (_request != null)
                            await hubConnect.takeOrder(_request.OrderId, _driverAddress);
                        break;
                    }
                case "cancelOrder":
                    string? orderIdStr = root.GetProperty("orderId").GetString();
                    if (int.TryParse(orderIdStr, out int orderId))
                        await CancelOrderAsync(orderId);
                    break;
                case "skipOrder":
                    orderIdStr = root.GetProperty("orderId").GetString();
                    var isDriverSkip = root.GetProperty("isSkipDriver").GetBoolean();

                    if (int.TryParse(orderIdStr, out orderId))
                        await SkipOrderAsync(orderId, isDriverSkip ? (byte)1 : (byte)0);
                    break;
                case "arrivedToClient":
                    if (_request == null) break;
                    await hubConnect.ArrivedToClient(_request.OrderId);
                    await GetRouteToKuda();
                    break;
                case "getRouteToKuda":
                    {
                        await GetRouteToKuda();
                        break;
                    }
                case "startTrip":
                    {
                        await StartTripAsync();
                        break;
                    }
                case "competeTrip":
                    {
                        await CompeteTripAsync();
                        break;
                    }
                case "assessClient":
                    {
                        if (int.TryParse(root.GetProperty("rating").GetString(), out int rating))
                        {
                            await poezdkaService.AssessPoezdkaAsync(_request.OrderId , rating);
                            await hubConnect.RemoveFromGroupAsync(_request.OrderId);
                            await SentDefaultSettings();
                        }
                        //await CompeteTripAsync();
                        break;
                    }
                
            }
        }
        //public async Task OnHubConnectionClosed(Exception? exception)
        //{
        //    await Application.Current.Dispatcher.InvokeAsync(() =>
        //        CallJsAsync("hubConnectionLost", new
        //        {
        //            message = "Соединение с сервером прервано"
        //        }));

        //}


        private async Task StartTripAsync()
        {
            await hubConnect.StartTripAsync(_request.OrderId);
        }
        private async Task SentDefaultSettings()
        {
            var DriverStatsDto = await profileService.GetBalanceAndOrderAsync();
            var dataMess = new {
                balance = DriverStatsDto.Balance,
                countOrder = DriverStatsDto.OrderCount
            };
            CallJsAsync("SetDefaultSet", dataMess);
        }
        private async Task CompeteTripAsync()
        {
            await hubConnect.CompeteTripAsync(_request.OrderId);
        }
        private async Task GetRouteToKuda()
        {
            if (_request == null) return;
            await UpdateRouteAsync(_request.orderRequest.AddressKuda);

            await hubConnect.SendRouteInfoFromTo(_request.OrderId, _routeInfoDriverToPoint);
            CallJsAsync("routeToKuda", new { routeInfo = _routeInfoDriverToPoint });
        }
        private async Task CancelOrderAsync(int orderId)
        {
            //await orderService.CancelOrderAsync(orderId);
            await hubConnect.CancelOrderAsync(orderId);

        }
        private async Task SkipOrderAsync(int orderId, byte isSkipDriver)
        {
            //await orderService.CancelOrderAsync(orderId);
            await hubConnect.SkipOrderAsync(orderId, isSkipDriver);
            _request = null;

        }

        public async Task<RouteInfo> GetRoutFromTo(RoutePoint from, RoutePoint to)
        {
            if (!RoutingService.IsValidPoint(from) || !RoutingService.IsValidPoint(to))
            {
                return new();
            }
            var routeInfeFromTo = new RouteInfo();
            switch (TypeRoute)
            {
                case "Yandex":
                    {
                        routeInfeFromTo = await routingService.GetRouteAsync(from, to);

                        break;
                    }
                case "Mapbox":
                    {
                        routeInfeFromTo = await routingService.GetRouteAsync(from, to, useMapbox: true);
                        break;
                    }
            }
            return routeInfeFromTo;
        }
        private async Task UpdateRouteAsync(RoutePoint to)
        {
            if (_request == null) return;
            var _from = _driverAddress;
            _routeInfoDriverToPoint = await GetRoutFromTo(_from, to);
        }


        public async Task NewOrder(GetDriverRequest request)
        {
            _request = request;
            //string js = JsonSerializer.Serialize(request, JsHelper.JsonOptions);
            //Debug.WriteLine(js);

            await UpdateRouteAsync(_request.orderRequest.AddressOtkuda);

            var messageData = new
            {
                request,
                routeDriverToClent = _routeInfoDriverToPoint
            };


            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                CallJsAsync("newOrder", messageData);
            });
            //CallJsAsync("newOrder", messageData);
        }
        public void SetPointAsync( RoutePoint point, bool addressName = false)
        {
            var messageData = new
            {
                point
            };
            //var jsArgs = $"{JsHelper.JsStr(which)},{JsHelper.JsNum(point.Lat)},{JsHelper.JsNum(point.Lon)},{JsHelper.JsStr(point.Address)}";
            CallJsAsync("setPoint", messageData);
        }

        public async Task SelectPointAsync(object address, string uri, bool IsCoord = false)
        {
            try
            {
                RoutePoint point = await geocodeService.GeocodeAddressAsync(address, uri);
                //if (point == null)
                //{
                //    await ShowNoticeAsync("Адрес не найден");
                //    return;
                //}
                _driverAddress = point;

                SetPointAsync(point, IsCoord);

                //await UpdateRouteAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Ошибка геокодера: " + ex);
            }
        }

        public async Task CancelOrder(int orderId, string title="", string subtitle = "")
        {
            _routeInfoDriverToPoint = new();
            _request = null;
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                if (!string.IsNullOrWhiteSpace(title))
                    CallJsAsync("notifyCancelOrder", new { orderId, title, subtitle });
                else
                    CallJsAsync("notifyCancelOrder", new { orderId, title = "Поездка отменена", subtitle = "Заказ отменён" });
            });
            await hubConnect.RemoveFromGroupAsync(orderId);

        }

        public async Task TimeIsUp()
        {
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                CallJsAsync("timeIsUp", new { });
            });
        }

        public async Task OrderAssigned()
        {
            await  Application.Current.Dispatcher.InvokeAsync(() =>
            {
                CallJsAsync("orderAssigned", new { });
            });
        }

        public async Task WaybillExpired(string message)
        {
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                CallJsAsync("waybillExpired", new { message });
            });
            try
            {
                await hubConnect.DisconnectAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Disconnect after WaybillExpired: {ex.Message}");
            }
        }

    }
}
