using System;
using System.Text.Json.Serialization;

namespace Taxi.Core.Models.Waybill
{
    public class WaybillDTO
    {
        public int Id { get; set; }
        public string Number { get; set; } = "";
        public DateTime StartedAt { get; set; }
        public DateTime? ReturnTime { get; set; }
        public int VehicleId { get; set; }
        public string VehicleGovNumber { get; set; } = "";
        public string VehicleBrandModel { get; set; } = "";
        public bool TechStateOk { get; set; }
        public string TechComment { get; set; } = "";
        public DateTime MedcheckAt { get; set; }
        public bool MedcheckResultOk { get; set; }
        public string MedcheckComment { get; set; } = "";
        public int FuelStartLiters { get; set; }
        public int? FuelEndLiters { get; set; }
        public DateTime? ShiftOpenedAt { get; set; }
        public DateTime? ShiftClosedAt { get; set; }
        public int? OrdersCount { get; set; }

        [JsonIgnore]
        public string StatusText => ReturnTime != null ? "Закрыт"
            : (ShiftClosedAt != null || FuelEndLiters != null) ? "Ожидает подтверждения" : "Активен";

        [JsonIgnore]
        public bool CanClose =>
            ReturnTime == null && ShiftClosedAt == null && ShiftOpenedAt != null;

        [JsonIgnore]
        public string VehicleText => $"{VehicleBrandModel} · {VehicleGovNumber}";

        [JsonIgnore]
        public string PeriodText => ShiftOpenedAt is DateTime opened
                ? $"{opened:dd.MM HH:mm}" + (ShiftClosedAt is DateTime closed ? $" — {closed:dd.MM HH:mm}" : "")
                : $"выдан {StartedAt:dd.MM HH:mm}";

        [JsonIgnore]
        public string FuelText =>
            FuelEndLiters is int end ? $"Топливо: {FuelStartLiters} → {end} л" : $"Топливо на выезде: {FuelStartLiters} л";
    }
}
