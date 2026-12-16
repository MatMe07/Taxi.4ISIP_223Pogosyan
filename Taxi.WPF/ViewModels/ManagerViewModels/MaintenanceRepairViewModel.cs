using MaterialDesignThemes.Wpf;
using System.Collections.ObjectModel;
using System.Windows;
using Taxi.Core.Models.DB;
using Taxi.WPF.Commands;
using Taxi.WPF.Models;
using Taxi.WPF.Services;
using Taxi.WPF.Views.Dialogs;

namespace Taxi.WPF.ViewModels.ManagerViewModels
{
    public class MaintenanceRepairViewModel : ViewModelBase
    {

        private readonly MaintenanceService _maintenanceService;
        private readonly AddEditMaintenanceUC _addEditMaintenanceUC;
        public MaintenanceRepairViewModel(MaintenanceService maintenanceService, AddEditMaintenanceUC addEditMaintenanceUC)
        {
            _maintenanceService = maintenanceService;
            _addEditMaintenanceUC = addEditMaintenanceUC;
        }

        private List<MaintenanceDTO> _allMaintenances = new();
        public ObservableCollection<MaintenanceDTO> Maintenances { get; } = [];
        public async Task Loaded()
        {
            _allMaintenances = await _maintenanceService.GetAllMaintenanceAsync();
            ApplyFilter();
        }
        private string _search = "";
        public string Search
        {
            get { return _search; }
            set
            {
                _search = value;
                OnPropertyChanged(nameof(Search));
                ApplyFilter();
            }
        }
        private string _statusFilter = "All";
        public string StatusFilter
        {
            get => _statusFilter;
            set
            {
                if (_statusFilter == value) return;
                _statusFilter = value;
                OnPropertyChanged(nameof(StatusFilter));
                ApplyFilter();
            }
        }
        private RelayCommand _SetFilterCommand;
        public RelayCommand SetFilterCommand
        {
            get
            {
                return _SetFilterCommand ??= new RelayCommand(obj =>
                {
                    StatusFilter = obj?.ToString() ?? "All";
                });
            }
        }

        private AsyncRelayCommand _BtnAddTOCommand;
        public AsyncRelayCommand BtnAddTOCommand
        {
            get
            {
                return _BtnAddTOCommand ??= new AsyncRelayCommand(async obj =>
                {
                    _addEditMaintenanceUC.SelectedMaintenance = null;
                    var result = await DialogHost.Show(_addEditMaintenanceUC, "AddVehicleDialog");
                    if (result is MaintenanceDTO)
                        await Loaded();
                });
            }
        }

        private AsyncRelayCommand _BtnEditTOCommand;
        public AsyncRelayCommand BtnEditTOCommand
        {
            get
            {
                return _BtnEditTOCommand ??= new AsyncRelayCommand(async obj =>
                {
                    if (obj is not MaintenanceDTO selected) return;
                    _addEditMaintenanceUC.SelectedMaintenance = selected;
                    var result = await DialogHost.Show(_addEditMaintenanceUC, "AddVehicleDialog");
                    if (result is MaintenanceDTO)
                        await Loaded();
                });
            }
        }


        private void ApplyFilter()
        {
            var filtered = _allMaintenances ?? Enumerable.Empty<MaintenanceDTO>();
            filtered = StatusFilter switch
            {
                "Planned" => filtered.Where(m => m.StatusId == 3 || m.Status is "Запланировано"),
                "InWork" => filtered.Where(m => m.StatusId == 1 || m.Status == "В работе" || m.Status == "В процессе"),
                "Done" => filtered.Where(m => m.StatusId == 2 || m.Status == "Завершено" || m.Status == "Выполнено"),
                "My" => filtered.Where(m => m.ManagerId == AppSettings.Instance.userSession.User.Id),
                _ => filtered
            };
            if (!string.IsNullOrWhiteSpace(Search))
            {
                var term = Search.Trim();
                filtered = filtered.Where(m =>
                    (m.GovNumber?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (m.DisplayType?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
            }

            Maintenances.Clear();
            foreach (var item in filtered)
                Maintenances.Add(item);
        }
    }
}
