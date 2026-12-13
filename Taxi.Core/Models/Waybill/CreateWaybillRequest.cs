using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Taxi.Core.Models.Waybill
{
    public class CreateWaybillRequest
    {
        public int VehicleId { get; set; }
        public int FuelStartLiters { get; set; }
        public string TechComment { get; set; } = "";
    }
}
