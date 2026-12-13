using MaterialDesignThemes.Wpf;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Taxi.Core.Models.Waybill;
using Taxi.WPF.Commands;
using Taxi.WPF.Services;
using Taxi.WPF.Services.HubServices;
using Taxi.WPF.ViewModels.DialogsVM;
using Taxi.WPF.Views.Dialogs;

namespace Taxi.WPF.ViewModels.ProfileViewModels
{
    public class ProfileWaybillsViewModel : ViewModelBase
    {
        private readonly WaybillService _waybillService;
        private readonly RideHubService _hubService;
        private readonly CloseWaybillUC _closeWaybillUC;
        private readonly CreateWaybillUC _createWaybillUC;

        public ProfileWaybillsViewModel(
            WaybillService waybillService,
            RideHubService hubService,
            CloseWaybillUC closeWaybillUC,
            CreateWaybillUC createWaybillUC)
        {
            _waybillService = waybillService;
            _hubService = hubService;
            _closeWaybillUC = closeWaybillUC;
            _createWaybillUC = createWaybillUC;
        }

        public ObservableCollection<WaybillDTO> Waybills { get; } = new();

        private bool _hasNoWaybills;
        public bool HasNoWaybills
        {
            get => _hasNoWaybills;
            private set
            {
                _hasNoWaybills = value;
                OnPropertyChanged(nameof(HasNoWaybills));
            }
        }

        private bool _canOpenShift;
        public bool CanOpenShift
        {
            get => _canOpenShift;
            private set
            {
                _canOpenShift = value;
                OnPropertyChanged(nameof(CanOpenShift));
            }
        }

        public async void Load()
        {
            try
            {
                var items = await _waybillService.GetMyAsync();
                Waybills.Clear();
                foreach (var item in items)
                    Waybills.Add(item);

                HasNoWaybills = Waybills.Count == 0;
                CanOpenShift = !Waybills.Any(w => w.ReturnTime == null);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось загрузить путевые листы: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private AsyncRelayCommand? _btnCreateWaybill;
        public AsyncRelayCommand BtnCreateWaybill =>
            _btnCreateWaybill ??= new AsyncRelayCommand(async _ => await CreateWaybillAsync());

        private async Task CreateWaybillAsync()
        {
            if (!CanOpenShift) return;

            var dialogViewModel = _createWaybillUC.DataContext as CreateWaybillViewModel;
            if (dialogViewModel is null) return;

            dialogViewModel.Load();
            //_createWaybillUC.
            var result = await DialogHost.Show(_createWaybillUC, "AddVehicleDialog");
            if (result is WaybillDTO)
                Load();
        }

        private AsyncRelayCommand? _btnCloseWaybill;
        public AsyncRelayCommand BtnCloseWaybill =>
            _btnCloseWaybill ??= new AsyncRelayCommand(async parameter => await CloseWaybillAsync(parameter as WaybillDTO));

        private async Task CloseWaybillAsync(WaybillDTO? waybill)
        {
            if (waybill is null || !waybill.CanClose) return;

            if (_hubService.IsConnected)
            {
                MessageBox.Show("Сначала завершите смену на карте, затем закройте её здесь.",
                    "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dialogViewModel = _closeWaybillUC.DataContext as CloseWaybillViewModel;
            if (dialogViewModel is null) return;

            dialogViewModel.Waybill = waybill;

            var result = await DialogHost.Show(_closeWaybillUC, "AddVehicleDialog");
            if (result is WaybillDTO)
                Load();
        }
    }
}
