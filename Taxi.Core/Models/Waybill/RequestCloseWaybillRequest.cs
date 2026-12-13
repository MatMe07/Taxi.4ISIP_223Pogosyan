using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Taxi.Core.Models.Waybill
{
    public class RequestCloseWaybillRequest
    {
        public int WaybillId { get; set; }
        public int FuelEndLiters { get; set; }
    }
}
