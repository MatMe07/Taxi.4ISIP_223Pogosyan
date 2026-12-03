using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Taxi.Core.SharedHub
{
    public interface IGeneralContract
    {
        Task JoinOrderGroup(string orderId);

        Task CancelOrder(int orderId, string title = "", string subtitle = ""); 
    }
}
