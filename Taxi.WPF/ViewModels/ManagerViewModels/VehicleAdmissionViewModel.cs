using System.Data;
using System.Reflection.Metadata;
using Taxi.Core.Models.DB;
using Taxi.WPF.Services;

namespace Taxi.WPF.ViewModels.ManagerViewModels
{
    public class VehicleAdmissionViewModel : ViewModelBase
    {
        private readonly VehiclesServices _vehiclesServices;
        private readonly VehicleDocumentService _vehicleDocumentService;

        public VehicleAdmissionViewModel(VehiclesServices vehiclesServices, VehicleDocumentService vehicleDocumentService)
        {
            _vehiclesServices = vehiclesServices;
            _vehicleDocumentService = vehicleDocumentService;
        }

        private DataView _rows = new DataTable().DefaultView;
        public DataView Rows
        {
            get => _rows;
            private set
            {
                _rows = value;
                OnPropertyChanged(nameof(Rows));
            }
        }

        public async Task Loaded()
        {
            var vehicles = await _vehiclesServices.GetAllVehiclesAsync();
            var documents = await _vehicleDocumentService.GetAllAsync();
            var types = await _vehicleDocumentService.GetTypesAsync();
            //await Task.WhenAll(vehiclesTask, documentsTask, typesTask);

            types = types.OrderBy(t => t.Id).GroupBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First()).ToList();
            var documentsByVehicle = documents.GroupBy(d => d.VehicleId).ToDictionary(g => g.Key, g => g.ToList());
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            var table = new DataTable();
            table.Columns.Add("Госномер", typeof(string));
            foreach (var type in types.Where(type => !table.Columns.Contains(type.Name)))
            {
                table.Columns.Add(type.Name, typeof(string));
            }
            table.Columns.Add("Допуск", typeof(string));

            foreach (var vehicle in vehicles.OrderBy(v => v.GovNumber))
            {
                var vehicleDocuments = documentsByVehicle.TryGetValue(vehicle.Id, out var list) ? list : [];
                var row = table.NewRow();
                var missing = new List<string>();

                row["Госномер"] = vehicle.GovNumber;
                foreach (var type in types)
                {
                    var ok = vehicleDocuments.Any(d => d.DocTypeId == type.Id &&  
                                    d.IsActive && (d.EndDate == null || d.EndDate >= today));
                    var message = $"Нет {type.Name}";
                    row[type.Name] = ok ? "ОК" : message;
                    if (!ok) missing.Add(message);
                }
                row["Допуск"] = BuildAdmission(vehicle.IsActive, missing);
                table.Rows.Add(row);
            }

            Rows = table.DefaultView;
        }

        private static string BuildAdmission(bool isActive, List<string> missing)
        {
            if (!isActive) return "Архив";
            return missing.Count == 0 ? "Допущено" : string.Join("; ", missing);
        }

        private static bool IsValid(VehicleDocumentDTO document, DateOnly today)
        {
            return document.IsActive && (document.EndDate == null || document.EndDate >= today);
        }
    }
}
