using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Taxi.Core.Models.Waybill
{
    public class WaybillResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = "";
        public string Code { get; set; } = "";
        public WaybillDTO? Waybill { get; set; }
    }
}
