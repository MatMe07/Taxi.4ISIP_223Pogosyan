using MaterialDesignThemes.Wpf;
using System.Windows;
using Taxi.Core.Models.Waybill;
using Taxi.WPF.Commands;
using Taxi.WPF.Services;

namespace Taxi.WPF.ViewModels.DialogsVM
{
    public class CloseWaybillViewModel : ViewModelBase
    {
        private readonly WaybillService _waybillService;

        public CloseWaybillViewModel(WaybillService waybillService)
        {
            _waybillService = waybillService;
        }

        private WaybillDTO? _waybill;
        public WaybillDTO? Waybill
        {
            get => _waybill;
            set
            {
                _waybill = value;
                if (value != null)
                    FuelEndLiters = value.FuelStartLiters;
                OnPropertyChanged(nameof(Waybill));
                OnPropertyChanged(nameof(WaybillNumber));
                OnPropertyChanged(nameof(VehicleText));
                OnPropertyChanged(nameof(FuelStartText));
            }
        }

        public string WaybillNumber => Waybill?.Number ?? "";
        public string VehicleText => Waybill?.VehicleText ?? "";
        public string FuelStartText => $"Топливо на выезде: {Waybill?.FuelStartLiters ?? 0} л";

        private int _fuelEndLiters;
        public int FuelEndLiters
        {
            get => _fuelEndLiters;
            set
            {
                _fuelEndLiters = value;
                OnPropertyChanged(nameof(FuelEndLiters));
            }
        }

        private AsyncRelayCommand? _sendCommand;
        public AsyncRelayCommand SendCommand =>
            _sendCommand ??= new AsyncRelayCommand(async _ => await SendAsync());

        private async System.Threading.Tasks.Task SendAsync()
        {
            if (Waybill is null) return;

            var result = await _waybillService.RequestCloseAsync(Waybill.Id, FuelEndLiters);
            if (!result.Success)
            {
                MessageBox.Show(result.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            DialogHost.Close("AddVehicleDialog", result.Waybill);
        }
    }
}
