using Microsoft.EntityFrameworkCore;
using Taxi.API.Server.Models;
using Taxi.Core.Models.DB;
using Taxi.Core.Models.Maintenance;

namespace Taxi.API.Server.Services
{
    public class MaintenanceService : BaseService
    {
        public MaintenanceService(TaxiBaseContext context) : base(context)
        {

        }

        public async Task<List<MaintenanceDTO>> GetAllMaintenanceAsync()
        {
            var items = await _context.Maintenances
                .Include(s => s.Status)
                .Include(v => v.Vehicle)
                .Include(m => m.Manager)
                .OrderByDescending(m => m.Id)
                .ToListAsync();

            return items.Select(ToDto).ToList();
        }

        public async Task<List<MaintenanceStatusDTO>> GetStatusesAsync()
        {
            return await _context.MaintenaceStatuses
                .OrderBy(s => s.Id)
                .Select(s => new MaintenanceStatusDTO { Id = s.Id, Name = s.Name })
                .ToListAsync();
        }

        public async Task<MaintenanceSaveResponse> AddMaintenanceAsync(MaintenanceDTO dto, int managerId)
        {
            var validation = await ValidateAsync(dto, isNew: true);
            if (validation != null) return validation;

            var status = await ResolveStatusAsync(dto);
            if (status == null)
                return Fail("Некорректный статус");

            var entity = new Taxi.API.Server.Models.Maintenance
            {
                VehicleId = dto.VehicleId,
                IsPlanned = dto.IsPlanned,
                PlannedDate = dto.PlannedDate,
                StartedAt = dto.StartedAt,
                FinishedAt = dto.FinishedAt,
                Description = dto.Description?.Trim() ?? "",
                Cost = dto.Cost,
                ManagerId = managerId,
                StatusId = status.Id,
                IsDone = status.Id == 2
            };

            ApplyStatusRules(entity, status.Id);
            _context.Maintenances.Add(entity);
            await _context.SaveChangesAsync();

            return await SuccessAsync(entity.Id, "ТО/ремонт создан");
        }

        public async Task<MaintenanceSaveResponse> UpdateMaintenanceAsync(MaintenanceDTO dto, int userId)
        {
            var entity = await _context.Maintenances.FirstOrDefaultAsync(m => m.Id == dto.Id);
            if (entity == null)
                return Fail("Запись ТО не найдена");

            if (entity.ManagerId != userId)
                return Fail("Редактировать может только менеджер, создавший запись");

            // Автомобиль и тип работы при редактировании не меняются
            dto.VehicleId = entity.VehicleId;
            dto.IsPlanned = entity.IsPlanned;
            dto.ManagerId = entity.ManagerId;

            var validation = await ValidateAsync(dto, isNew: false);
            if (validation != null) return validation;

            var status = await ResolveStatusAsync(dto);
            if (status == null)
                return Fail("Некорректный статус");

            // Автомобиль и тип работы при редактировании не меняются
            entity.PlannedDate = dto.PlannedDate;
            entity.StartedAt = dto.StartedAt;
            entity.FinishedAt = dto.FinishedAt;
            entity.Description = dto.Description?.Trim() ?? "";
            entity.Cost = dto.Cost;
            entity.StatusId = status.Id;
            entity.IsDone = status.Id == 2;

            ApplyStatusRules(entity, status.Id);
            await _context.SaveChangesAsync();

            return await SuccessAsync(entity.Id, "Изменения сохранены");
        }

        private async Task<MaintenanceSaveResponse?> ValidateAsync(MaintenanceDTO dto, bool isNew)
        {
            if (dto.VehicleId <= 0)
                return Fail("Выберите автомобиль");

            var vehicleExists = await _context.Vehicles.AnyAsync(v => v.Id == dto.VehicleId);
            if (!vehicleExists)
                return Fail("Автомобиль не найден");

            if (string.IsNullOrWhiteSpace(dto.Description))
                return Fail("Заполните описание");

            if (dto.Cost < 0)
                return Fail("Стоимость не может быть отрицательной");

            if (dto.IsPlanned && dto.PlannedDate == null && dto.StatusId != 1 && dto.StatusId != 2)
                return Fail("Укажите дату планового ТО");

            if (!dto.IsPlanned && dto.StartedAt == null)
                return Fail("Укажите дату начала");

            if (dto.StatusId == 1 && dto.StartedAt == null)
                return Fail("Укажите дату начала работ");

            if (dto.StatusId == 2)
            {
                if (dto.FinishedAt == null)
                    return Fail("Укажите дату завершения");
                if (dto.StartedAt == null && dto.PlannedDate == null)
                    return Fail("Укажите дату начала работ");
            }

            if (dto.FinishedAt != null && dto.StartedAt != null && dto.FinishedAt < dto.StartedAt)
                return Fail("Дата завершения не может быть раньше даты начала");

            return null;
        }

        private async Task<MaintenaceStatus?> ResolveStatusAsync(MaintenanceDTO dto)
        {
            if (dto.StatusId > 0)
                return await _context.MaintenaceStatuses.FirstOrDefaultAsync(s => s.Id == dto.StatusId);

            if (!string.IsNullOrWhiteSpace(dto.Status))
                return await _context.MaintenaceStatuses.FirstOrDefaultAsync(s => s.Name == dto.Status);

            var defaultName = dto.IsPlanned ? "Запланировано" : "В процессе";
            return await _context.MaintenaceStatuses.FirstOrDefaultAsync(s => s.Name == defaultName);
        }

        private static void ApplyStatusRules(Taxi.API.Server.Models.Maintenance entity, int statusId)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            switch (statusId)
            {
                case 1: // В процессе
                    entity.StartedAt ??= today;
                    entity.FinishedAt = null;
                    entity.IsDone = false;
                    if (!entity.IsPlanned)
                        entity.PlannedDate ??= entity.StartedAt;
                    break;
                case 2: // Выполнено
                    entity.StartedAt ??= entity.PlannedDate ?? today;
                    entity.FinishedAt ??= today;
                    entity.IsDone = true;
                    break;
                case 3: // Запланировано
                    entity.FinishedAt = null;
                    entity.IsDone = false;
                    break;
            }
        }

        private async Task<MaintenanceSaveResponse> SuccessAsync(int id, string message)
        {
            var entity = await _context.Maintenances
                .Include(s => s.Status)
                .Include(v => v.Vehicle)
                .Include(m => m.Manager)
                .FirstOrDefaultAsync(m => m.Id == id);

            return new MaintenanceSaveResponse
            {
                IsSuccess = true,
                message = message,
                Maintenance = entity == null ? null : ToDto(entity)
            };
        }

        private static MaintenanceSaveResponse Fail(string message) => new() { IsSuccess = false, message = message };

        private static MaintenanceDTO ToDto(Taxi.API.Server.Models.Maintenance m)
        {
            return new MaintenanceDTO
            {
                Id = m.Id,
                VehicleId = m.VehicleId,
                GovNumber = m.Vehicle.GovNumber,
                IsPlanned = m.IsPlanned,
                IsDone = m.IsDone,
                PlannedDate = m.PlannedDate,
                StartedAt = m.StartedAt,
                FinishedAt = m.FinishedAt,
                Description = m.Description,
                StatusId = m.StatusId,
                Status = m.Status.Name,
                Cost = m.Cost ?? 0,
                ManagerId = m.ManagerId,
                ManagerFio = m.Manager == null ? "" : $"{m.Manager.LastName} {m.Manager.FirstName} {m.Manager.MiddleName}".Trim()
            };
        }
    }
}
