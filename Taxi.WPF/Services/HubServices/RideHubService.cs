using Microsoft.AspNetCore.SignalR.Client;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Data.Common;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Taxi.Core.Models.Map;
using Taxi.Core.SharedHub;
using Taxi.WPF.Models;

namespace Taxi.WPF.Services.HubServices
{
    public class RideHubService  : IAsyncDisposable
    {
        private readonly HubConnection _hubConnection;
        public event Func<Exception?, Task>? ConnectionClosed;
        //public event Action<string>? OnMessageReceived;
        public List<IDisposable> _subscriptions = [];
        private CancellationTokenSource _cts;

        public bool IsConnected => _hubConnection.State == HubConnectionState.Connected;

        public RideHubService(string baseAddress)
        {
            var hubUrl = $"{baseAddress.TrimEnd('/')}/hubs/ride";
            ;
            _hubConnection = new HubConnectionBuilder().WithUrl(hubUrl, options =>
            {
                options.AccessTokenProvider = () => Task.FromResult(AppSettings.Instance.userSession.access_token.AccesToken);
            })
                .WithStatefulReconnect().Build();
            //_hubConnection.Closed += async error =>
            //{
            //    await ConnectionClosed?.Invoke(error);
            //};
            //BindingAllMethodsInInterface<IRideContract>(this);
        }


        public async Task GetDriver(int orderId)
        {
            if (_hubConnection.State == HubConnectionState.Connected)
                await _hubConnection.InvokeAsync("GetDriver",  orderId);
        }

        public async Task AddToGroupAsync(int orderId)
        {
            if (_hubConnection.State == HubConnectionState.Connected)

                await _hubConnection.InvokeAsync("AddToGroup", $"order:{orderId}");
        }
        public async Task RemoveFromGroupAsync(int orderId)
        {
            if (_hubConnection.State == HubConnectionState.Connected)

                await _hubConnection.InvokeAsync("RemoveFromGroup", $"order:{orderId}");
        }


        public async Task takeOrder(int orderId, RoutePoint driverPoint)
        {
            if (_hubConnection.State == HubConnectionState.Connected)

                await _hubConnection.InvokeAsync("TakeOrder", orderId, driverPoint);
        }
        public async Task StartTripAsync(int orderId)
        {
            if (_hubConnection.State == HubConnectionState.Connected)

                await _hubConnection.InvokeAsync("StartTripAsync", orderId);

        }
        public async Task CompeteTripAsync(int orderId)
        {
            if (_hubConnection.State == HubConnectionState.Connected)

                await _hubConnection.InvokeAsync("CompeteTrip", orderId);

        }
        public async Task ArrivedToClient(int orderId)
        {
            if (_hubConnection.State == HubConnectionState.Connected)

                await _hubConnection.InvokeAsync("ArrivedToClient", orderId);
        }
        public async Task CancelOrderAsync(int orderId)
        {
            if (_hubConnection.State == HubConnectionState.Connected)

                await _hubConnection.InvokeAsync("CancelOrderAsync", orderId);
        }
        public async Task SkipOrderAsync(int orderId, byte isSkipDriver)
        {
            if (_hubConnection.State == HubConnectionState.Connected)

                await _hubConnection.InvokeAsync("SkipOrderAsync", orderId, isSkipDriver);
        }
        public async Task SendRouteInfoFromTo(int orderId, RouteInfo routeInfo)
        {
            if (_hubConnection.State == HubConnectionState.Connected)

                await _hubConnection.InvokeAsync("SendRouteInfoFromTo", orderId, routeInfo);
        }


        public void BindingAllMethodsInInterface<TInterface>(TInterface realize) 
        {
            var df = typeof(TInterface);
            var methods = typeof(TInterface).GetMethods();
            foreach (var method in methods)
            {
                var paramTypes = method.GetParameters().Select(p=>p.ParameterType).ToArray();
                var subscription = _hubConnection.On(method.Name, paramTypes, async args =>
                {
                    var result = method.Invoke(realize, args);
                    if (result is Task task)
                    {
                        await task;
                    }
                });
                _subscriptions.Add(subscription);
            }

        }


        public async Task UpdateStatusDriverAsync(CancellationToken token)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(4));

            try
            {
                while ( await timer.WaitForNextTickAsync(token))
                {
                    if (_hubConnection.State == HubConnectionState.Connected)
                    {
                        await _hubConnection.InvokeAsync("UpdateStatusDriver", cancellationToken: token);
                    }
                }

            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
            }
        }


        public async Task StartAsync(CancellationToken token = default, bool isDriver = false)
        {
            _cts = CancellationTokenSource.CreateLinkedTokenSource(token);
            if (_hubConnection.State == HubConnectionState.Disconnected)
            {
                try
                {
                    await _hubConnection.StartAsync(_cts.Token);
                }
                catch (Exception ex)
                {
                    ConnectionClosed?.Invoke(ex);
                    throw; 
                }
                if (_hubConnection.State != HubConnectionState.Connected)
                    ConnectionClosed?.Invoke(null);
                if (isDriver)
                {
                    UpdateStatusDriverAsync(_cts.Token);
                }
            }
        }
        public async Task DisconnectAsync()
        {
            await _cts.CancelAsync();
            if (_hubConnection is not null)
            {
                await _hubConnection.StopAsync();
            }
        }

        async ValueTask IAsyncDisposable.DisposeAsync()
        {
            await _cts.CancelAsync();
            if (_hubConnection is not null)
            {
                await _hubConnection.DisposeAsync();
            }
            _cts.Dispose();
            _cts = null;
        }
    }
}
