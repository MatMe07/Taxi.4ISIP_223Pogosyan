using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Taxi.Core.Models
{
    public enum RideResponseCode
    {
        Ok,
        NoWaybill,
        Expired,
        ShiftClosed,
        NoMed,
        NoTech,
        NoDriver,
        Cancelled
    }

    public class RideResponse
    {
        public string message { get; set; }
        public bool isAllowed { get; set; }
        public RideResponseCode code { get; set; } = RideResponseCode.Ok;
    }
}
