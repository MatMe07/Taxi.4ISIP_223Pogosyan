using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Taxi.Core.Models.Map;
using Taxi.Core.Models.Order;

namespace Taxi.Core.SharedHub
{
    public interface IClientContract : IGeneralContract
    {
        //void ResponseNewOrder(bool isCreated, int orderId);
        Task AcceptOrder(SendClientAcceptOrder sendClientAccept);
        Task ArrivedToClient();
        Task StartTripAsync();
        Task SendRouteInfoFromTo(int orderID, RouteInfo routeInfo);
    }
}
