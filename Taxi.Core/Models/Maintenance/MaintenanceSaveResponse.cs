using Taxi.Core.Models.DB;

namespace Taxi.Core.Models.Maintenance
{
    public class MaintenanceSaveResponse
    {
        public string message { get; set; } = "";
        public bool IsSuccess { get; set; }
        public MaintenanceDTO? Maintenance { get; set; }
    }
}
