using MaterialDesignThemes.Wpf;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using Taxi.Core.Models.DB;
using Taxi.Core.Models.Waybill;
using Taxi.WPF.Commands;
using Taxi.WPF.Models;
using Taxi.WPF.Services;

namespace Taxi.WPF.ViewModels.DialogsVM
{
    public class CreateWaybillViewModel : ViewModelBase
    {
        private readonly WaybillService _waybillService;

        public CreateWaybillViewModel(WaybillService waybillService)
        {
            _waybillService = waybillService;
        }

        public string _driverFio ;
        public string DriverFio
        {
            get => _driverFio;
            set
            {
                _driverFio = value;
                OnPropertyChanged(nameof(DriverFio));
            }

        } 
        public string _startedAtText;
        public string StartedAtText
        {
            get => _startedAtText;
            set
            {
                _startedAtText = value;
                OnPropertyChanged(nameof(StartedAtText));
            }
        }

        public ObservableCollection<VehicleDTO> AvailableVehicles { get; } = new();

        private VehicleDTO? _selectedVehicle;
        public VehicleDTO? SelectedVehicle
        {
            get => _selectedVehicle;
            set
            {
                _selectedVehicle = value;
                OnPropertyChanged(nameof(SelectedVehicle));
            }
        }

        private int _fuelStartLiters;
        public int FuelStartLiters
        {
            get => _fuelStartLiters;
            set
            {
                _fuelStartLiters = value == null ? 0 : value;
                OnPropertyChanged(nameof(FuelStartLiters));
            }
        }

        private string _techComment = "";
        public string TechComment
        {
            get => _techComment;
            set
            {
                _techComment = value;
                OnPropertyChanged(nameof(TechComment));
            }
        }

        private bool _hasNoVehicles;
        public bool HasNoVehicles
        {
            get => _hasNoVehicles;
            private set
            {
                _hasNoVehicles = value;
                OnPropertyChanged(nameof(HasNoVehicles));
            }
        }

        public async void Load()
        {
            DriverFio = AppSettings.Instance.userSession?.User?.FIO ?? "";
            StartedAtText = DateTime.Now.ToString("dd.MM.yyyy HH:mm"); 
            HasNoVehicles = false;
            try
            {
                var vehicles = await _waybillService.GetAvailableVehiclesAsync();
                AvailableVehicles.Clear();
                foreach (var vehicle in vehicles)
                    AvailableVehicles.Add(vehicle);

                HasNoVehicles = AvailableVehicles.Count == 0;
                if (SelectedVehicle is null && AvailableVehicles.Count > 0)
                    SelectedVehicle = AvailableVehicles[0];
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось загрузить автомобили: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private AsyncRelayCommand? _sendCommand;
        public AsyncRelayCommand SendCommand =>
            _sendCommand ??= new AsyncRelayCommand(async _ => await SendAsync());

        private async Task SendAsync()
        {
            if (SelectedVehicle is null)
            {
                MessageBox.Show("Выберите автомобиль", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (FuelStartLiters < 0)
            {
                MessageBox.Show("Топливо на выезде не может быть отрицательным", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = await _waybillService.CreateAsync(new CreateWaybillRequest
            {
                VehicleId = SelectedVehicle.Id,
                FuelStartLiters = FuelStartLiters,
                TechComment = TechComment
            });

            if (!result.Success)
            {
                MessageBox.Show(result.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Load();
                return;
            }

            DialogHost.Close("AddVehicleDialog", result.Waybill);
        }
    }
}
