using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Taxi.Core.Models.Order
{
    public class OrderSearching
    {
        public int OrderId { get; set; }
        public List<int> SkippedDriversIds { get; set; }

        public bool IsFinished { get; set; }
    }
}
