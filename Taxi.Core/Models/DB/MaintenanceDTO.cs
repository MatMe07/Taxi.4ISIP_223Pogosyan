namespace Taxi.Core.Models.DB
{
    public class MaintenanceDTO
    {
        public int Id { get; set; }

        public int VehicleId { get; set; }

        public string GovNumber { get; set; } = "";
        public bool IsPlanned { get; set; }

        public string DisplayType => IsPlanned ? "Плановое ТО" : "Внеплановый ремонт";
        public int StatusId { get; set; }
        public string Status { get; set; } = "";
        public bool? IsDone { get; set; }

        public DateOnly? PlannedDate { get; set; }
        public DateOnly? StartedAt { get; set; }
        public DateOnly? FinishedAt { get; set; }
        public string? Description { get; set; }
        public decimal Cost { get; set; }

        public int ManagerId { get; set; }
        public string ManagerFio { get; set; } = "";

    }
}
