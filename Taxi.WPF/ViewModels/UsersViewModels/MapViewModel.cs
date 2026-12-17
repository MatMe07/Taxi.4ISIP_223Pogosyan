using Microsoft.Web.WebView2.Wpf;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using Taxi.Core.Models.DB;
using Taxi.Core.Models.Map;
using Taxi.Core.Models.Order;
using Taxi.Core.SharedHub;
using Taxi.src.Taxi.Map.Helpers;
using Taxi.WPF.Models;
using Taxi.WPF.Services;
using Taxi.WPF.Services.HubServices;

namespace Taxi.WPF.ViewModels.UsersViewModels
{
    public class MapViewModel : ViewModelBase, IClientContract
    {

        private readonly GeocodeService geocodeService;
        private readonly RoutingService routingService;
        private readonly TariffService tariffService;
        private readonly PaymentMethodService paymentMethodService;
        private readonly ProfileService profileService;
        private readonly OrderService orderService;
        private readonly PoezdkaService poezdkaService;
        private readonly RideHubService hubConnect;


        private string TypeRoute;

        public Action<string, object> CallJsAsync {  get; set; }

        private RoutePoint _from;
        private RoutePoint _to;
        private RouteInfo _routeInfoFromTo;
        private SendClientAcceptOrder? _sendClientAcceptOrder;
        //private RouteData _routeData;

        public MapViewModel(GeocodeService _geocodeService, RoutingService _routingService, 
            TariffService _tariffService, PaymentMethodService _paymentMethod, PoezdkaService _poezdkaService,
            ProfileService _profileSerivce, OrderService orderService, RideHubService hubService)
        {
            //MyWebView = webView;
            var baseAddress = Environment.GetEnvironmentVariable("BaseAddress");
            geocodeService = _geocodeService;
            routingService = _routingService;
            tariffService = _tariffService;
            paymentMethodService = _paymentMethod;
            profileService = _profileSerivce;
            this.orderService = orderService;
            poezdkaService = _poezdkaService;
            hubConnect = hubService;
            TypeRoute = Environment.GetEnvironmentVariable("TypeRoute");    
            _from = new RoutePoint();
            _to = new RoutePoint();
            _routeInfoFromTo = new();
            AppSettings.Instance.PropertyChanged += OnAppSettingsChanged;

            hubConnect.BindingAllMethodsInInterface<IClientContract>(this);
            hubConnect.BindingAllMethodsInInterface<IGeneralContract>(this);
        }

        private void OnAppSettingsChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(AppSettings.Instance.Theme))
            {
                CallJsAsync("changeTheme", new { Theme = AppSettings.Instance.Theme });
            }
        }

        public async Task ShowNoticeAsync(string message)
        {
            
            CallJsAsync("showNotice", new { Text = JsHelper.JsStr(message) });
        }

        public async Task<IEnumerable<TariffDTO>> GetTariffDTOs()
        {
            return await tariffService.GetAllTariffsAsync(_routeInfoFromTo, _to.Lat!= 0.0); 
        }

        private async Task UpdateTariff()
        {
            var tariffs_ = await GetTariffDTOs();
            var messageData = new
            {
                tariffs = tariffs_.ToList(),
                routeInfo = _routeInfoFromTo
            };
            CallJsAsync("updateTariff", messageData);

        }

        public async Task SetPointAsync(string which, RoutePoint point, string who = "client")
        {


            if (which == "from")
                _from = point;
            else
                _to = point;

            //if (!string.IsNullOrWhiteSpace(_from.Address) && !string.IsNullOrWhiteSpace(_to.Address))
            //    _routeInfeFromTo = await GetRoutFromTo(_from, _to);

            var tariffs_ = await GetTariffDTOs();

            var messageData = new
            {
                who,
                Which = which,
                Lat = point.Lat,
                Lon = point.Lon,
                Address = point.Address,
                tariffs = tariffs_.ToList(),
                routeInfo = _routeInfoFromTo
            };
            //var jsArgs = $"{JsHelper.JsStr(which)},{JsHelper.JsNum(point.Lat)},{JsHelper.JsNum(point.Lon)},{JsHelper.JsStr(point.Address)}";
            CallJsAsync( "setPoint", messageData);
        }

        public async Task WebMessage(JsonElement root)
        {
            if (!root.TryGetProperty("type", out JsonElement typeElement))
                return;

            switch (typeElement.GetString())
            {
                case "ready":
                    //await viewModel.SetDefaultFromAsync();
                    await hubConnect.StartAsync();
                    await SentDefaultSettings();
                    break;

                case "destinationSelected":
                    await SelectPointAsync(root.GetProperty("address").GetString(), "to", root.GetProperty("uri").GetString());
                    break;


                case "destinationSelectedKuda":
                    await SelectPointAsync(root.GetProperty("address").GetString(), "to", root.GetProperty("uri").GetString());
                    break;


                case "destinationSelectedOtkuda":
                    await SelectPointAsync(root.GetProperty("address").GetString() ?? "", "from", root.GetProperty("uri").GetString());
                    break;

                case "destinationOtkudaCoord":
                    await SelectPointAsync(root.GetProperty("address_coord").Deserialize<List<double>>() ?? [], "from", "", IsCoord: true);
                    break;

                case "changePaymentMethod":
                    string rawValue = root.GetProperty("selectedPaymentMethodId").GetString();

                    if (int.TryParse(rawValue, out int paymentMethodId))
                    {
                        await profileService.ChangePaymentMethod(AppSettings.Instance.userSession.User.ClientProfile?.Id ?? 0, paymentMethodId);
                    }
                    break;
                case "getUserLocation":
                    //await UserCurrentPointAsync();
                    break;
                case "createNewOrder":
                    string tariff = root.GetProperty("selectTariff").GetString();
                    string payment = root.GetProperty("paymentId").GetString();
                    string paymentAmountStr = root.GetProperty("paymentAmount").GetString();
                    if (int.TryParse(tariff, out int tariffId) &&
                        int.TryParse(payment, out int paymentId) &&
                        decimal.TryParse(paymentAmountStr, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal paymentAmount))    
                    {
                        await CreateNewOrder(tariffId, paymentId, paymentAmount);
                    }
                    break;
                case "cancelOrder":
                    string orderIdStr = root.GetProperty("orderId").GetString();
                    if (int.TryParse(orderIdStr, out int orderId))
                        await CancelOrderAsync(orderId);
                    break;
                case "updateTariffs":
                    await UpdateTariff();
                    break;
                case "getDriverRoute":
                    await SendClientDriverRouteAsync();
                    break;
                case "assessDriver":
                    if (int.TryParse(root.GetProperty("rating").GetString(), out int rating))
                    {
                        if (rating != -1)
                            await poezdkaService.AssessPoezdkaAsync(_sendClientAcceptOrder.OrderId, rating);
                        await hubConnect.RemoveFromGroupAsync(_sendClientAcceptOrder.OrderId);
                        _routeInfoFromTo = new();
                        _from = new RoutePoint { Address = _to.Address, Lat = _to.Lat, Lon = _to.Lon };
                        _to = new();
                        _sendClientAcceptOrder = null;
                    }
                    break;
            }
            //await UpdateRouteAsync();
        }


        private async Task CancelOrderAsync(int orderId)
        {
            await hubConnect.CancelOrderAsync(orderId);
            //await orderService

        }

        private async Task CreateNewOrder(int tariffId, int paymentId, decimal paymentAmount)
        {
            var (isCreated, orderId) = await orderService.CreateNewOrderAsync(
                AppSettings.Instance.userSession.User.ClientProfile.Id,
                tariffId,
                _from,
                _to,
                paymentId,
                paymentAmount,
                _routeInfoFromTo
                );

            if ( isCreated )
            {
                var messageData = new
                {
                    isCreated,
                    orderId
                };

                CallJsAsync("GoToWaitingDriver", messageData);
                await hubConnect.AddToGroupAsync(orderId.Value);
            }

        }
        private async Task SentDefaultSettings()
        {
            var allPaymentsMethod = await paymentMethodService.GetPaymentMethods();
            var dataMess = new
            {
                allPaymentsMethod = allPaymentsMethod.ToList(),
                //coutnPaymet = allPaymentsMethod.Count(),
                selectPaymentMethod = AppSettings.Instance.userSession.User.ClientProfile?.DefaultPaymentMethodId,
            };
            CallJsAsync("SetDefaultSet", dataMess);
        }

        public async Task<RouteInfo> GetRoutFromTo(RoutePoint from, RoutePoint to)
        {
            if (!RoutingService.IsValidPoint(from) || !RoutingService.IsValidPoint(to))
            {
                await ShowNoticeAsync("Сначала выберите обе точки");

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

        private async Task UpdateRouteAsync()
        {
            _routeInfoFromTo = await GetRoutFromTo(_from, _to);
            Debug.WriteLine(_routeInfoFromTo.DurationSeconds);
            var tariffs_ = await GetTariffDTOs();
            var routeData = new
            {
                _routeInfoFromTo.Coordinates,
                StartPoint = new[] { _from.Lat, _from.Lon },
                EndPoint = new[] { _to.Lat, _to.Lon },
                tariffs = tariffs_.ToList(),
                routeInfo = _routeInfoFromTo
            };

            CallJsAsync("showRoute", routeData);
            //Debug.WriteLine($"showRoute = {routeData}");
        }

        //public async Task UserCurrentPointAsync()
        //{
        //    Debug.WriteLine("hello________________________________");
        //    var pos = await GeolocationService.GetLocationAsync();
        //    double lat = pos.Coordinate.Point.Position.Latitude;
        //    double lon = pos.Coordinate.Point.Position.Longitude;

        //    if (lat == 0 && lon == 0)
        //    {
        //        await ShowNoticeAsync("Местоположение недоступно");
        //        return;
        //    }
        //    RoutePoint pointUser = await geocodeService.GeocodeAddressAsync(new List<double>
        //    {
        //        lat,lon
        //    });
        //    await SetPointAsync("from", pointUser, true);

        //    await UpdateRouteAsync();
        //}


        public async Task SelectPointAsync(object address, string napravlenie, string uri, bool IsCoord = false)
        {
            try
            {
                RoutePoint point = await geocodeService.GeocodeAddressAsync(address, uri);
                if (point == null)
                {
                    await ShowNoticeAsync("Адрес не найден");
                    return;
                }

                await SetPointAsync(napravlenie, point);

                //await 

                await UpdateRouteAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Ошибка геокодера: " + ex);
            }
        }



        public async Task SendClientDriverRouteAsync()
        {
            
            var routeInfoDrToClient = await GetRoutFromTo(_sendClientAcceptOrder.AddressDriver, _from);
            //var message
            CallJsAsync("showRouteMain", routeInfoDrToClient);

        }
        public async Task AcceptOrderAsync(SendClientAcceptOrder sendClientAcceptOrder)
        {
            _sendClientAcceptOrder = sendClientAcceptOrder;
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                CallJsAsync("acceptOrder", sendClientAcceptOrder);
            });
        }

        public async Task CancelOrder(int orderId, string title = "", string subtitle = "")
        {
            _sendClientAcceptOrder = null; 
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                if (!string.IsNullOrWhiteSpace(title))
                {
                    CallJsAsync("notifyCancelOrder", new {orderId, title, subtitle });

                }
                else
                {
                    var message = new { orderId, title = "Поездка отменена", subtitle = "Заказ отменён" };
                    Debug.WriteLine(message.title);

                    CallJsAsync("notifyCancelOrder", message);

                }
            });
            await hubConnect.RemoveFromGroupAsync(orderId);

        }

        public async Task ArrivedToClientAsync()
        {
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                CallJsAsync("arrivedToClient", new { });
            });
        }

        public async Task SendRouteInfoFromToAsync(int orderID, RouteInfo routeInfo)
        {
            
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                CallJsAsync("showRouteMain", routeInfo);
            });
        }

        public async Task StartTripAsync()
        {
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                CallJsAsync("startTrip", new { });
            });
        }

        public async Task CompeteTripAsync()
        {

            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                CallJsAsync("competeTrip", new { });
            });

        }

    }

}