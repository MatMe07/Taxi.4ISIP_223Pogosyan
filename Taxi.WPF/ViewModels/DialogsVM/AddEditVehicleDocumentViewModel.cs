using MaterialDesignThemes.Wpf;
using System.Collections.ObjectModel;
using System.Windows;
using Taxi.Core.Models.DB;
using Taxi.WPF.Commands;
using Taxi.WPF.Models;
using Taxi.WPF.Services;

namespace Taxi.WPF.ViewModels.DialogsVM
{
    public class AddEditVehicleDocumentViewModel : ViewModelBase
    {
        private readonly VehicleDocumentService _vehicleDocumentService;
        private readonly VehiclesServices _vehiclesServices;
        private bool _isLoading;

        public AddEditVehicleDocumentViewModel(VehicleDocumentService vehicleDocumentService, VehiclesServices vehiclesServices)
        {
            _vehicleDocumentService = vehicleDocumentService;
            _vehiclesServices = vehiclesServices;
        }

        public ObservableCollection<VehicleDTO> Vehicles { get; } = new();
        public ObservableCollection<VehicleDocumentTypeDTO> DocTypes { get; } = new();

        private VehicleDocumentDTO _original = new();
        private VehicleDocumentDTO _model = new();
        public VehicleDocumentDTO Model
        {
            get => _model;
            set
            {
                _model = value;
                OnPropertyChanged(nameof(Model));
                OnPropertyChanged(nameof(StartDateDt));
                OnPropertyChanged(nameof(EndDateDt));
                OnPropertyChanged(nameof(ManagerFio));
            }
        }

        private VehicleDTO? _selectedVehicle;
        public VehicleDTO? SelectedVehicle
        {
            get => _selectedVehicle;
            set
            {
                _selectedVehicle = value;
                if (!_isLoading && value != null && IsAddMode)
                {
                    Model.VehicleId = value.Id;
                    Model.GovNumber = value.GovNumber;
                    Model.VehicleName = $"{value.Brand} {value.Model}".Trim();
                }
                OnPropertyChanged(nameof(SelectedVehicle));
            }
        }

        private VehicleDocumentTypeDTO? _selectedDocType;
        public VehicleDocumentTypeDTO? SelectedDocType
        {
            get => _selectedDocType;
            set
            {
                _selectedDocType = value;
                if (!_isLoading && value != null && IsAddMode)
                {
                    Model.DocTypeId = value.Id;
                    Model.DocTypeName = value.Name;
                }
                OnPropertyChanged(nameof(SelectedDocType));
            }
        }

        private int CurrentUserId => AppSettings.Instance.userSession?.User?.Id ?? 0;
        private string CurrentUserFio => (AppSettings.Instance.userSession?.User?.FIO ?? "").Trim();

        public bool IsEditMode { get; private set; }
        public bool IsAddMode => !IsEditMode;
        public bool CanEditVehicleOrType => IsAddMode;
        public bool CanEditRecord => IsAddMode || Model.VerifiedByUserId == CurrentUserId;
        public string Title => IsEditMode ? "Редактирование страховки ТС" : "Новая страховка ТС";
        public string SaveButtonText => IsEditMode ? "Сохранить изменения" : "Сохранить";
        public string ManagerFio => IsAddMode ? string.IsNullOrWhiteSpace(CurrentUserFio) ? "—" : CurrentUserFio
            : string.IsNullOrWhiteSpace(Model.VerifiedByUserFio) ? "—" : Model.VerifiedByUserFio;

        public DateTime? StartDateDt
        {
            get => Model.StartDate == default ? null : Model.StartDate.ToDateTime(TimeOnly.MinValue);
            set
            {
                Model.StartDate = value.HasValue ? DateOnly.FromDateTime(value.Value) : default;
                OnPropertyChanged(nameof(StartDateDt));
            }
        }

        public DateTime? EndDateDt
        {
            get => Model.EndDate?.ToDateTime(TimeOnly.MinValue);
            set
            {
                Model.EndDate = value.HasValue ? DateOnly.FromDateTime(value.Value) : null;
                OnPropertyChanged(nameof(EndDateDt));
            }
        }

        public async Task LoadAsync(VehicleDocumentDTO? selected)
        {
            _isLoading = true;
            try
            {
                IsEditMode = selected != null;
                await LoadDefauldsAsync(selected);

                if (selected == null)
                {
                    _original = new VehicleDocumentDTO();
                    Model = new VehicleDocumentDTO
                    {
                        StartDate = DateOnly.FromDateTime(DateTime.Today),
                        IsActive = true,
                        VerifiedByUserId = CurrentUserId,
                        VerifiedByUserFio = CurrentUserFio,
                        VerifiedAt = DateTime.UtcNow
                    };
                    SelectedVehicle = Vehicles.FirstOrDefault();
                    SelectedDocType = DocTypes.FirstOrDefault();

                    if (SelectedVehicle != null)
                    {
                        Model.VehicleId = SelectedVehicle.Id;
                        Model.GovNumber = SelectedVehicle.GovNumber;
                        Model.VehicleName = $"{SelectedVehicle.Brand} {SelectedVehicle.Model}".Trim();
                    }

                    if (SelectedDocType != null)
                    {
                        Model.DocTypeId = SelectedDocType.Id;
                        Model.DocTypeName = SelectedDocType.Name;
                    }
                }
                else
                {
                    _original = Clone(selected);
                    Model = Clone(selected);
                    SelectedVehicle = Vehicles.FirstOrDefault(v => v.Id == selected.VehicleId);
                    SelectedDocType = DocTypes.FirstOrDefault(t => t.Id == selected.DocTypeId);
                }

                NotifyAll();
            }
            finally
            {
                _isLoading = false;
                NotifyAll();
            }
        }

        private async Task LoadDefauldsAsync(VehicleDocumentDTO? selected)
        {
            var vehicles = await _vehiclesServices.GetAllVehiclesAsync();
            Vehicles.Clear();
            foreach (var v in vehicles.Where(v => v.IsActive || (selected != null && v.Id == selected.VehicleId)).OrderBy(v => v.GovNumber))
                Vehicles.Add(v);

            var types = await _vehicleDocumentService.GetTypesAsync();
            DocTypes.Clear();
            foreach (var t in types)
                DocTypes.Add(t);
        }

        private void NotifyAll()
        {
            OnPropertyChanged(nameof(IsEditMode));
            OnPropertyChanged(nameof(IsAddMode));
            OnPropertyChanged(nameof(CanEditVehicleOrType));
            OnPropertyChanged(nameof(CanEditRecord));
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(SaveButtonText));
            OnPropertyChanged(nameof(ManagerFio));
            OnPropertyChanged(nameof(SelectedVehicle));
            OnPropertyChanged(nameof(SelectedDocType));
            OnPropertyChanged(nameof(StartDateDt));
            OnPropertyChanged(nameof(EndDateDt));
        }

        private string? Validate()
        {
            if (IsAddMode)
            {
                if (SelectedVehicle == null || Model.VehicleId <= 0) return "Выберите автомобиль.";
                if (SelectedDocType == null || Model.DocTypeId <= 0) return "Выберите тип страховки.";
                if (Model.StartDate == default) return "Укажите дату начала.";
            }
            else if (!CanEditRecord)
            {
                return "Редактировать может только менеджер, утвердивший страховку.";
            }

            if (string.IsNullOrWhiteSpace(Model.DocNumber)) return "Укажите номер полиса.";
            if (Model.EndDate != null && Model.EndDate < Model.StartDate)
                return "Дата окончания не может быть раньше даты начала.";

            return null;
        }

        private bool HasChanges()
        {
            if (IsAddMode) return true;
            return (_original.DocNumber ?? "") != (Model.DocNumber ?? "")
                || _original.EndDate != Model.EndDate
                || _original.IsActive != Model.IsActive;
        }

        private AsyncRelayCommand? _saveCommand;
        public AsyncRelayCommand SaveCommand => _saveCommand ??= new AsyncRelayCommand(async _ =>
        {
            var error = Validate();
            if (error != null)
            {
                MessageBox.Show(error, "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!HasChanges())
            {
                MessageBox.Show("Изменений нет.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            Model.DocNumber = Model.DocNumber?.Trim() ?? "";

            if (IsAddMode)
            {
                Model.VerifiedByUserId = CurrentUserId;
                Model.VerifiedByUserFio = CurrentUserFio;
                Model.VerifiedAt = DateTime.UtcNow;
            }
            else
            {
                Model.VehicleId = _original.VehicleId;
                Model.VehicleName = _original.VehicleName;
                Model.GovNumber = _original.GovNumber;
                Model.DocTypeId = _original.DocTypeId;
                Model.DocTypeName = _original.DocTypeName;
                Model.StartDate = _original.StartDate;
                Model.VerifiedByUserId = _original.VerifiedByUserId;
                Model.VerifiedByUserFio = _original.VerifiedByUserFio;
                Model.VerifiedAt = _original.VerifiedAt;
            }

            var response = IsAddMode ? await _vehicleDocumentService.AddAsync(Model)  : await _vehicleDocumentService.UpdateAsync(Model);

            if (!response.IsSuccess)
            {
                MessageBox.Show(response.message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            MessageBox.Show(response.message, "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogHost.Close("AddVehicleDialog", response.Document ?? Model);
        });

        private RelayCommand? _cancelCommand;
        public RelayCommand CancelCommand => _cancelCommand ??= new RelayCommand(_ =>
        {
            if (IsEditMode && CanEditRecord && HasChanges())
            {
                var result = MessageBox.Show("Вы действительно хотите выйти? Данные потеряются!", "Предупреждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result != MessageBoxResult.Yes) return;
            }

            DialogHost.Close("AddVehicleDialog", null);
        });

        private static VehicleDocumentDTO Clone(VehicleDocumentDTO d) => new()
        {
            Id = d.Id,
            VehicleId = d.VehicleId,
            VehicleName = d.VehicleName,
            GovNumber = d.GovNumber,
            DocTypeId = d.DocTypeId,
            DocTypeName = d.DocTypeName,
            DocNumber = d.DocNumber,
            StartDate = d.StartDate,
            EndDate = d.EndDate,
            VerifiedByUserId = d.VerifiedByUserId,
            VerifiedByUserFio = d.VerifiedByUserFio,
            VerifiedAt = d.VerifiedAt,
            IsActive = d.IsActive
        };
    }
}
