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
    public class VehicleInsuranceViewModel : ViewModelBase
    {
        private readonly VehicleDocumentService _vehicleDocumentService;
        private readonly AddEditVehicleDocumentUC _addEditVehicleDocumentUC;

        public VehicleInsuranceViewModel(VehicleDocumentService vehicleDocumentService,
            AddEditVehicleDocumentUC addEditVehicleDocumentUC)
        {
            _vehicleDocumentService = vehicleDocumentService;
            _addEditVehicleDocumentUC = addEditVehicleDocumentUC;
        }

        private List<VehicleDocumentDTO> _allDocuments = new();
        public ObservableCollection<VehicleDocumentDTO> Documents { get; } = [];

        private string _search = "";
        public string Search
        {
            get => _search;
            set
            {
                _search = value;
                OnPropertyChanged(nameof(Search));
                ApplyFilter();
            }
        }

        public async Task Loaded()
        {
            _allDocuments = await _vehicleDocumentService.GetAllAsync();
            ApplyFilter();
        }

        private AsyncRelayCommand? _btnAddInsuranceCommand;
        public AsyncRelayCommand BtnAddInsuranceCommand => _btnAddInsuranceCommand ??= new AsyncRelayCommand(async _ =>
        {
            _addEditVehicleDocumentUC.SelectedDocument = null;
            var result = await DialogHost.Show(_addEditVehicleDocumentUC, "AddVehicleDialog");
            if (result is VehicleDocumentDTO)
                await Loaded();
        });

        private AsyncRelayCommand? _btnEditInsuranceCommand;
        public AsyncRelayCommand BtnEditInsuranceCommand => _btnEditInsuranceCommand ??= new AsyncRelayCommand(async obj =>
        {
            if (obj is not VehicleDocumentDTO selected) return;

            var currentUserId = AppSettings.Instance.userSession?.User?.Id ?? 0;
            if (selected.VerifiedByUserId != currentUserId)
            {
                MessageBox.Show("Редактировать может только менеджер, утвердивший страховку.", "Доступ запрещен",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _addEditVehicleDocumentUC.SelectedDocument = selected;
            var result = await DialogHost.Show(_addEditVehicleDocumentUC, "AddVehicleDialog");
            if (result is VehicleDocumentDTO)
                await Loaded();
        });

        private AsyncRelayCommand? _btnDeleteInsuranceCommand;
        public AsyncRelayCommand BtnDeleteInsuranceCommand => _btnDeleteInsuranceCommand ??= new AsyncRelayCommand(async obj =>
        {
            if (obj is not VehicleDocumentDTO selected) return;

            var currentUserId = AppSettings.Instance.userSession?.User?.Id ?? 0;
            if (selected.VerifiedByUserId != currentUserId)
            {
                MessageBox.Show("Удалять может только менеджер, утвердивший страховку.", "Доступ запрещен",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var confirm = MessageBox.Show("Деактивировать страховку?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            var result = await _vehicleDocumentService.DeleteAsync(selected.Id);
            MessageBox.Show(result.message, result.IsSuccess ? "Готово" : "Ошибка",
                MessageBoxButton.OK, result.IsSuccess ? MessageBoxImage.Information : MessageBoxImage.Warning);
            if (result.IsSuccess)
                await Loaded();
        });

        private void ApplyFilter()
        {
            var filtered = _allDocuments.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(Search))
            {
                var term = Search.Trim();
                filtered = filtered.Where(d =>
                    (d.GovNumber?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (d.DocNumber?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
            }

            Documents.Clear();
            foreach (var document in filtered)
                Documents.Add(document);
        }
    }
}
