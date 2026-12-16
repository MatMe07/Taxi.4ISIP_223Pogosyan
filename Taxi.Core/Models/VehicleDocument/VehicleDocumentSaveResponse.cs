using Taxi.Core.Models.DB;

namespace Taxi.Core.Models.VehicleDocument
{
    public class VehicleDocumentSaveResponse
    {
        public string message { get; set; } = "";
        public bool IsSuccess { get; set; }
        public VehicleDocumentDTO? Document { get; set; }
    }
}
