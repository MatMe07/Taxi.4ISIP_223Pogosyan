using Microsoft.EntityFrameworkCore;
using Taxi.API.Server.Models;
using Taxi.Core.Models.DB;
using Taxi.Core.Models.VehicleDocument;

namespace Taxi.API.Server.Services
{
    public class VehicleDocumentsService(TaxiBaseContext context) : BaseService(context)
    {
        public async Task<List<VehicleDocumentDTO>> GetAllAsync()
        {
            var documents = await _context.VehicleDocuments .Include(d => d.Vehicle)
                .Include(d => d.DocType).Include(d => d.VerifiedByUser)
                .OrderByDescending(d => d.StartDate).ToListAsync();

            return documents.Select(ToDto).ToList();
        }

        public async Task<List<VehicleDocumentTypeDTO>> GetTypesAsync()
        {
            return await _context.VehicleDocumentTypes.OrderBy(t => t.Id)
                .Select(t => new VehicleDocumentTypeDTO { Id = t.Id, Name = t.Name })
                .ToListAsync();
        }

        public async Task<VehicleDocumentSaveResponse> AddAsync(VehicleDocumentDTO dto, int userId)
        {
            var validation = await ValidateAsync(dto, isNew: true);
            if (validation != null) return Fail(validation);

            var document = new VehicleDocument
            {
                VehicleId = dto.VehicleId,
                DocTypeId = dto.DocTypeId,
                DocNumber = dto.DocNumber.Trim(),
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                VerifiedByUserId = userId,
                VerifiedAt = DateTime.UtcNow,
                IsActive = dto.IsActive
            };

            _context.VehicleDocuments.Add(document);
            await _context.SaveChangesAsync();

            return await SuccessAsync(document.Id, "Страховка добавлена");
        }

        public async Task<VehicleDocumentSaveResponse> UpdateAsync(VehicleDocumentDTO dto, int userId)
        {
            var document = await _context.VehicleDocuments.FirstOrDefaultAsync(d => d.Id == dto.Id);
            if (document == null) return Fail("Запись не найдена");
            if (document.VerifiedByUserId != userId) return Fail("Редактировать может только менеджер, утвердивший страховку");

            var validation = await ValidateAsync(dto, isNew: false);
            if (validation != null) return Fail(validation);

            document.DocNumber = dto.DocNumber.Trim();
            document.EndDate = dto.EndDate;
            document.IsActive = dto.IsActive;

            await _context.SaveChangesAsync();

            return await SuccessAsync(document.Id, "Изменения сохранены");
        }

        public async Task<VehicleDocumentSaveResponse> DeleteAsync(int id, int userId)
        {
            var document = await _context.VehicleDocuments.FirstOrDefaultAsync(d => d.Id == id);
            if (document == null) return Fail("Запись не найдена");
            if (document.VerifiedByUserId != userId) return Fail("Удалять может только менеджер, утвердивший страховку");

            document.IsActive = false;
            await _context.SaveChangesAsync();

            return await SuccessAsync(document.Id, "Страховка деактивирована");
        }

        private async Task<string?> ValidateAsync(VehicleDocumentDTO dto, bool isNew)
        {
            if (isNew)
            {
                if (dto.VehicleId <= 0) return "Выберите автомобиль";
                if (!await _context.Vehicles.AnyAsync(v => v.Id == dto.VehicleId)) return "Автомобиль не найден";
                if (dto.DocTypeId <= 0) return "Выберите тип страховки";
                if (!await _context.VehicleDocumentTypes.AnyAsync(t => t.Id == dto.DocTypeId)) return "Тип страховки не найден";
                if (dto.StartDate == default) return "Укажите дату начала";
                if (await HasActiveOverlapAsync(dto))
                    return "Полис уже действует. Продлить можно только после его окончания.";
            }

            if (string.IsNullOrWhiteSpace(dto.DocNumber)) return "Укажите номер полиса";
            if (dto.EndDate != null && dto.EndDate < dto.StartDate)
                return "Дата окончания не может быть раньше даты начала";

            return null;
        }

        private async Task<bool> HasActiveOverlapAsync(VehicleDocumentDTO dto)
        {
            return await _context.VehicleDocuments.AnyAsync(d =>
                d.VehicleId == dto.VehicleId &&
                d.DocTypeId == dto.DocTypeId &&
                d.IsActive &&
                (d.EndDate == null || d.EndDate >= dto.StartDate));
        }

        private async Task<VehicleDocumentSaveResponse> SuccessAsync(int id, string message)
        {
            var document = await _context.VehicleDocuments.Include(d => d.Vehicle)
                .Include(d => d.DocType).Include(d => d.VerifiedByUser)
                .FirstOrDefaultAsync(d => d.Id == id);

            return new VehicleDocumentSaveResponse
            {
                IsSuccess = true,
                message = message,
                Document = document == null ? null : ToDto(document)
            };
        }

        private static VehicleDocumentSaveResponse Fail(string message)
        {
            return new VehicleDocumentSaveResponse { IsSuccess = false, message = message };
        }

        private static VehicleDocumentDTO ToDto(VehicleDocument d)
        {
            return new VehicleDocumentDTO
            {
                Id = d.Id,
                VehicleId = d.VehicleId,
                VehicleName = d.Vehicle == null ? "" : $"{d.Vehicle.Brand} {d.Vehicle.Model}".Trim(),
                GovNumber = d.Vehicle?.GovNumber ?? "",
                DocTypeId = d.DocTypeId,
                DocTypeName = d.DocType?.Name ?? "",
                DocNumber = d.DocNumber,
                StartDate = d.StartDate,
                EndDate = d.EndDate,
                VerifiedByUserId = d.VerifiedByUserId,
                VerifiedByUserFio = d?.VerifiedByUser is null ? "" : $"{d.VerifiedByUser.LastName} {d.VerifiedByUser.FirstName} {d.VerifiedByUser.MiddleName}".Trim(),
                VerifiedAt = d.VerifiedAt,
                IsActive = d.IsActive
            };
        }
        
    }
}
