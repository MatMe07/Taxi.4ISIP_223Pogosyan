using MaterialDesignThemes.Wpf;
using System.Collections.ObjectModel;
using System.Windows;
using Taxi.Core.Models.DB;
using Taxi.WPF.Commands;
using Taxi.WPF.Models;
using Taxi.WPF.Services;

namespace Taxi.WPF.ViewModels.DialogsVM
{
    public class AddEditMaintenanceViewModel : ViewModelBase
    {
        private readonly MaintenanceService _maintenanceService;
        private readonly VehiclesServices _vehiclesServices;
        private bool _isLoading;

        public AddEditMaintenanceViewModel(MaintenanceService maintenanceService, VehiclesServices vehiclesServices)
        {
            _maintenanceService = maintenanceService;
            _vehiclesServices = vehiclesServices;
        }

        public ObservableCollection<VehicleDTO> Vehicles { get; } = new();
        public ObservableCollection<MaintenanceStatusDTO> Statuses { get; } = new();

        private MaintenanceDTO _original = new();
        private MaintenanceDTO _model = new();
        public MaintenanceDTO Model
        {
            get => _model;
            set
            {
                _model = value;
                OnPropertyChanged(nameof(Model));
                OnPropertyChanged(nameof(IsPlanned));
                OnPropertyChanged(nameof(IsUnplanned));
                OnPropertyChanged(nameof(PlannedDateDt));
                OnPropertyChanged(nameof(StartedAtDt));
                OnPropertyChanged(nameof(FinishedAtDt));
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
                if (_selectedVehicle != null)
                {
                    Model.VehicleId = _selectedVehicle.Id;
                    Model.GovNumber = _selectedVehicle.GovNumber;
                }
                OnPropertyChanged(nameof(SelectedVehicle));
            }
        }

        private MaintenanceStatusDTO? _selectedStatus;
        public MaintenanceStatusDTO? SelectedStatus
        {
            get => _selectedStatus;
            set
            {
                _selectedStatus = value;
                if (_selectedStatus != null)
                {
                    Model.StatusId = _selectedStatus.Id;
                    Model.Status = _selectedStatus.Name;
                    Model.IsDone = _selectedStatus.Id == 2;
                    if (!_isLoading) ApplyStatusDefaults(_selectedStatus.Id);
                }
                OnPropertyChanged(nameof(SelectedStatus));
                OnPropertyChanged(nameof(ShowPlannedDate));
                OnPropertyChanged(nameof(ShowStartedAt));
                OnPropertyChanged(nameof(ShowFinishedAt));
            }
        }

        public bool IsEditMode { get; private set; }
        public bool IsAddMode => !IsEditMode;
        public bool IsOwner => !IsEditMode || Model.ManagerId == (AppSettings.Instance.userSession?.User?.Id ?? 0);
        public bool CanEditFields => IsAddMode || IsOwner;
        public bool CanEditVehicleOrType => IsAddMode;
        public string Title => IsEditMode ? "Редактирование ТО / ремонта" : "Новое ТО / ремонт";
        public string SaveButtonText => IsEditMode ? "Сохранить изменения" : "Сохранить";
        public string ManagerFio => string.IsNullOrWhiteSpace(Model.ManagerFio) ? "—" : Model.ManagerFio;

        public bool IsPlanned
        {
            get => Model.IsPlanned;
            set
            {
                if (Model.IsPlanned == value) return;
                Model.IsPlanned = value;
                OnPropertyChanged(nameof(IsPlanned));
                OnPropertyChanged(nameof(IsUnplanned));
                OnPropertyChanged(nameof(ShowPlannedDate));
                OnPropertyChanged(nameof(ShowStartedAt));

                if (!IsEditMode)
                {
                    if (value)
                    {
                        Model.PlannedDate ??= DateOnly.FromDateTime(DateTime.Today);
                        Model.StartedAt = null;
                        SetStatusById(3); 
                    }
                    else
                    {
                        Model.StartedAt ??= DateOnly.FromDateTime(DateTime.Today);
                        Model.PlannedDate = null;
                        SetStatusById(1); 
                    }
                    OnPropertyChanged(nameof(PlannedDateDt));
                    OnPropertyChanged(nameof(StartedAtDt));
                }
            }
        }
        public bool IsUnplanned
        {
            get => !IsPlanned;
            set => IsPlanned = !value;
        }

        public bool ShowPlannedDate => IsAddMode ? IsPlanned : (Model.IsPlanned && SelectedStatus?.Id == 3);
        public bool ShowStartedAt => IsAddMode ? !IsPlanned : (!Model.IsPlanned || SelectedStatus?.Id == 1 || SelectedStatus?.Id == 2 || Model.StartedAt != null);
        public bool ShowFinishedAt => IsEditMode && SelectedStatus?.Id == 2;

        public DateTime? PlannedDateDt
        {
            get => Model.PlannedDate?.ToDateTime(TimeOnly.MinValue);
            set
            {
                Model.PlannedDate = value.HasValue ? DateOnly.FromDateTime(value.Value) : null;
                OnPropertyChanged(nameof(PlannedDateDt));
            }
        }
        public DateTime? StartedAtDt
        {
            get => Model.StartedAt?.ToDateTime(TimeOnly.MinValue);
            set
            {
                Model.StartedAt = value.HasValue ? DateOnly.FromDateTime(value.Value) : null;
                OnPropertyChanged(nameof(StartedAtDt));
            }
        }
        public DateTime? FinishedAtDt
        {
            get => Model.FinishedAt?.ToDateTime(TimeOnly.MinValue);
            set
            {
                Model.FinishedAt = value.HasValue ? DateOnly.FromDateTime(value.Value) : null;
                OnPropertyChanged(nameof(FinishedAtDt));
            }
        }

        public async Task LoadAsync(MaintenanceDTO? selected)
        {
            _isLoading = true;
            try
            {
                IsEditMode = selected != null;
                OnPropertyChanged(nameof(IsEditMode));
                OnPropertyChanged(nameof(IsAddMode));
                OnPropertyChanged(nameof(Title));
                OnPropertyChanged(nameof(SaveButtonText));
                OnPropertyChanged(nameof(ShowFinishedAt));

                await LoadLookupsAsync(selected);

                if (selected == null)
                {
                    _original = new MaintenanceDTO();
                    Model = new MaintenanceDTO
                    {
                        IsPlanned = true,
                        PlannedDate = DateOnly.FromDateTime(DateTime.Today),
                        Cost = 0,
                        StatusId = 3,
                        Status = "Запланировано"
                    };
                    SelectedVehicle = null;
                    SetStatusById(3);
                }
                else
                {
                    _original = Clone(selected);
                    Model = Clone(selected);
                    SelectedVehicle = Vehicles.FirstOrDefault(v => v.Id == selected.VehicleId);
                    SetStatusById(selected.StatusId > 0 ? selected.StatusId : Statuses.FirstOrDefault(s => s.Name == selected.Status)?.Id ?? 3);
                }

                NotifyAll();
            }
            finally
            {
                _isLoading = false;
                NotifyAll();
            }
        }

        private void NotifyAll()
        {
            OnPropertyChanged(nameof(Model));
            OnPropertyChanged(nameof(IsPlanned));
            OnPropertyChanged(nameof(IsUnplanned));
            OnPropertyChanged(nameof(PlannedDateDt));
            OnPropertyChanged(nameof(StartedAtDt));
            OnPropertyChanged(nameof(FinishedAtDt));
            OnPropertyChanged(nameof(ShowPlannedDate));
            OnPropertyChanged(nameof(ShowStartedAt));
            OnPropertyChanged(nameof(ShowFinishedAt));
            OnPropertyChanged(nameof(IsOwner));
            OnPropertyChanged(nameof(CanEditFields));
            OnPropertyChanged(nameof(CanEditVehicleOrType));
            OnPropertyChanged(nameof(ManagerFio));
        }

        private async Task LoadLookupsAsync(MaintenanceDTO? selected)
        {
            var vehicles = await _vehiclesServices.GetAllVehiclesAsync();
            Vehicles.Clear();
            foreach (var v in vehicles.Where(v => v.IsActive || (selected != null && v.Id == selected.VehicleId)).OrderBy(v => v.GovNumber))
                Vehicles.Add(v);

            var statuses = await _maintenanceService.GetStatusesAsync();
            Statuses.Clear();
            foreach (var s in statuses)
            {
                if ((!selected?.IsPlanned ?? false) && s.Id == 3) continue;
                Statuses.Add(s);

            }

            if (Statuses.Count == 0)
            {
                Statuses.Add(new MaintenanceStatusDTO { Id = 1, Name = "В процессе" });
                Statuses.Add(new MaintenanceStatusDTO { Id = 2, Name = "Выполнено" });
                Statuses.Add(new MaintenanceStatusDTO { Id = 3, Name = "Запланировано" });
            }
        }

        private void SetStatusById(int statusId)
        {
            var status = Statuses.FirstOrDefault(s => s.Id == statusId);
            if (status != null)
                SelectedStatus = status;
        }

        private void ApplyStatusDefaults(int statusId)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            if (statusId == 1)
            {
                Model.StartedAt ??= today;
                Model.FinishedAt = null;
                Model.IsDone = false;
            }
            else if (statusId == 2)
            {
                Model.StartedAt ??= Model.PlannedDate ?? today;
                Model.FinishedAt ??= today;
                Model.IsDone = true;
            }
            else if (statusId == 3)
            {
                Model.FinishedAt = null;
                Model.IsDone = false;
            }
            OnPropertyChanged(nameof(StartedAtDt));
            OnPropertyChanged(nameof(FinishedAtDt));
            OnPropertyChanged(nameof(PlannedDateDt));
            OnPropertyChanged(nameof(ShowPlannedDate));
            OnPropertyChanged(nameof(ShowStartedAt));
            OnPropertyChanged(nameof(ShowFinishedAt));
        }

        private string? Validate()
        {
            if (SelectedVehicle == null || Model.VehicleId <= 0)
                return "Выберите автомобиль.";
            if (string.IsNullOrWhiteSpace(Model.Description))
                return "Заполните описание.";
            if (Model.Cost < 0)
                return "Стоимость не может быть отрицательной.";

            if (IsEditMode)
            {
                if (!IsOwner)
                    return "Редактировать может только менеджер, создавший запись.";
                if (SelectedStatus == null) return "Выберите статус.";
                if (SelectedStatus.Id == 3 && Model.PlannedDate == null)
                    return "Для статуса 'Запланировано' укажите плановую дату.";
                if (SelectedStatus.Id == 1 && Model.StartedAt == null)
                    return "Для статуса 'В процессе' укажите дату начала.";
                if (SelectedStatus.Id == 2 && Model.FinishedAt == null)
                    return "Для статуса 'Выполнено' укажите дату завершения.";
                if (Model.FinishedAt != null && Model.StartedAt != null && Model.FinishedAt < Model.StartedAt)
                    return "Дата завершения не может быть раньше даты начала.";
            }
            else
            {
                if (Model.IsPlanned && Model.PlannedDate == null)
                    return "Укажите дату планового ТО.";
                if (!Model.IsPlanned && Model.StartedAt == null)
                    return "Укажите дату начала ремонта.";
            }

            return null;
        }

        private bool HasChanges()
        {
            if (!IsEditMode) return true;
            return _original.VehicleId != Model.VehicleId
                || _original.IsPlanned != Model.IsPlanned
                || _original.StatusId != Model.StatusId
                || (_original.Description ?? "") != (Model.Description ?? "")
                || _original.Cost != Model.Cost
                || _original.PlannedDate != Model.PlannedDate
                || _original.StartedAt != Model.StartedAt
                || _original.FinishedAt != Model.FinishedAt;
        }

        private AsyncRelayCommand? _saveCommand;
        public AsyncRelayCommand SaveCommand => _saveCommand ??= new AsyncRelayCommand(async _ =>
        {
            if (IsEditMode && !IsOwner)
            {
                MessageBox.Show("Редактировать может только менеджер, создавший запись.", "Доступ запрещен",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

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

            Model.Description = Model.Description?.Trim();
            if (IsEditMode)
            { 
                Model.VehicleId = _original.VehicleId;
                Model.GovNumber = _original.GovNumber;
                Model.IsPlanned = _original.IsPlanned;
                Model.ManagerId = _original.ManagerId;
                Model.ManagerFio = _original.ManagerFio;

                if (SelectedStatus != null)
                {
                    Model.StatusId = SelectedStatus.Id;
                    Model.Status = SelectedStatus.Name;
                    Model.IsDone = SelectedStatus.Id == 2;
                }
            }
            else
            {
                if (Model.IsPlanned)
                {
                    Model.StatusId = 3;
                    Model.Status = "Запланировано";
                    Model.FinishedAt = null;
                    Model.IsDone = false;
                }
                else
                {
                    Model.StatusId = 1;
                    Model.Status = "В процессе";
                    Model.PlannedDate ??= Model.StartedAt;
                    Model.FinishedAt = null;
                    Model.IsDone = false;
                }
            }

            var response = IsEditMode ? await _maintenanceService.UpdateMaintenanceAsync(Model) : await _maintenanceService.AddMaintenanceAsync(Model);

            if (!response.IsSuccess)
            {
                MessageBox.Show(response.message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            MessageBox.Show(response.message, "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogHost.Close("AddVehicleDialog", response.Maintenance ?? Model);
        });

        private RelayCommand? _cancelCommand;
        public RelayCommand CancelCommand => _cancelCommand ??= new RelayCommand(_ =>
        {
            if (IsEditMode && IsOwner && HasChanges())
            {
                var res = MessageBox.Show("Вы действительно хотите выйти? Данные потеряются!", "Предупреждение",
                    MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (res != MessageBoxResult.Yes) return;
            }
            DialogHost.Close("AddVehicleDialog", null);
        });

        private static MaintenanceDTO Clone(MaintenanceDTO m) => new()
        {
            Id = m.Id,
            VehicleId = m.VehicleId,
            GovNumber = m.GovNumber,
            IsPlanned = m.IsPlanned,
            StatusId = m.StatusId,
            Status = m.Status,
            IsDone = m.IsDone,
            PlannedDate = m.PlannedDate,
            StartedAt = m.StartedAt,
            FinishedAt = m.FinishedAt,
            Description = m.Description,
            Cost = m.Cost,
            ManagerId = m.ManagerId,
            ManagerFio = m.ManagerFio
        };
    }
}
