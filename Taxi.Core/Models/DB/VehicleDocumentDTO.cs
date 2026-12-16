namespace Taxi.Core.Models.DB
{
    public class VehicleDocumentDTO
    {
        public int Id { get; set; }
        public int VehicleId { get; set; }
        public string VehicleName { get; set; } = "";
        public string GovNumber { get; set; } = "";

        public int DocTypeId { get; set; }
        public string DocTypeName { get; set; } = "";
        public string DocNumber { get; set; } = "";

        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }

        public int VerifiedByUserId { get; set; }
        public string VerifiedByUserFio { get; set; } = "";
        public DateTime VerifiedAt { get; set; }
        public bool IsActive { get; set; }
    }
}
