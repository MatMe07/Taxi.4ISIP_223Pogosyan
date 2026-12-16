using Microsoft.EntityFrameworkCore;
using Taxi.API.Server.Models;
using Taxi.Core.Models.DB;
using Taxi.Core.Models.Waybill;

namespace Taxi.API.Server.Services
{
    public class WaybillService(TaxiBaseContext context) : BaseService(context)
    {
        private static WaybillDTO ToDto(Waybill waybill)
        {
            return new WaybillDTO
            {
                Id = waybill.Id,
                Number = waybill.Number,
                StartedAt = waybill.StartedAt,
                ReturnTime = waybill.ReturnTime,
                VehicleId = waybill.VehicleId,
                VehicleGovNumber = waybill.Vehicle?.GovNumber ?? "",
                VehicleBrandModel = waybill.Vehicle is null ? "" : $"{waybill.Vehicle.Brand} {waybill.Vehicle.Model}".Trim(),
                TechComment = waybill.TechComment,
                MedcheckAt = waybill.MedcheckAt,
                MedcheckResultOk = waybill.MedcheckStateOk,
                FuelStartLiters = waybill.FuelStartLiters,
                FuelEndLiters = waybill.FuelEndLiters,
                ShiftOpenedAt = waybill.Shift?.OpenedAt,
                ShiftClosedAt = waybill.Shift?.ClosedAt,
                OrdersCount = waybill.Shift?.OrdersCount
            };
        }

        private async Task ExpireStaleAsync()
        {
            var now = DateTime.UtcNow;
            var threshold = now.AddHours(-24);

            var waybills = await _context.Waybills.Include(w => w.Shift)
                .Where(w => w.ReturnTime == null && (w.StartedAt < threshold || w.Shift != null && w.Shift.ClosedAt != null))
                .ToListAsync();

            if (waybills.Count == 0) return;

            foreach (var waybill in waybills)
            {
                var shift = waybill.Shift;
                if (waybill.StartedAt < threshold)
                {
                    waybill.ReturnTime = waybill.StartedAt.AddHours(24);
                    if (shift != null && shift.ClosedAt == null)
                    {
                        shift.ClosedAt = now;
                        shift.OrdersCount = await _context.Orders.CountAsync(o =>
                            o.DriverId == waybill.DriverId && o.CancelledAt == null &&
                            o.CreatedAt >= shift.OpenedAt && o.CreatedAt <= now);
                    }
                    continue;
                }

                // Дозакрытие старых записей, где смена уже была закрыта, но ReturnTime не проставлен.
                if (shift?.ClosedAt != null)
                {
                    waybill.ReturnTime = shift.ClosedAt;
                    if (shift.OrdersCount == null)
                    {
                        shift.OrdersCount = await _context.Orders.CountAsync(o =>
                            o.DriverId == waybill.DriverId && o.CancelledAt == null &&
                            o.CreatedAt >= shift.OpenedAt && o.CreatedAt <= shift.ClosedAt);
                    }
                }
            }

            await _context.SaveChangesAsync();
        }

        public async Task<List<VehicleDTO>> GetAvailableVehiclesAsync()
        {
            await ExpireStaleAsync();

            var busyVehicleIds = await _context.Waybills.Where(w => w.ReturnTime == null).Select(w => w.VehicleId)
                .Distinct().ToListAsync();

            return await _context.Vehicles.Include(v => v.Class)
                .Where(v => v.IsActive && !busyVehicleIds.Contains(v.Id))
                .Select(v => new VehicleDTO
                {
                    Id = v.Id,
                    GovNumber = v.GovNumber,
                    Brand = v.Brand,
                    Model = v.Model,
                    ClassId = v.ClassId,
                    ClassName = v.Class.Name,
                    Year = v.Year,
                    IsActive = v.IsActive
                }).ToListAsync();
        }

        public async Task<List<WaybillDTO>> GetMyAsync(int userId)
        {
            await ExpireStaleAsync();

            var driver = await _context.DriverProfiles
                .FirstOrDefaultAsync(d => d.UserId == userId);
            if (driver == null) return [];

            var waybills = await _context.Waybills.Include(w => w.Vehicle)
                .Include(w => w.Shift).Where(w => w.DriverId == driver.Id)
                .OrderByDescending(w => w.StartedAt).ToListAsync();

            return waybills.Select(ToDto).ToList();
        }

        public async Task<WaybillResponse> CreateAsync(int userId, CreateWaybillRequest request)
        {
            await ExpireStaleAsync();

            var driver = await _context.DriverProfiles
                .FirstOrDefaultAsync(d => d.UserId == userId);
            if (driver == null)
                return new WaybillResponse { Message = "Водитель не найден", Code = "NoDriver" };

            var hasActive = await _context.Waybills
                .AnyAsync(w => w.DriverId == driver.Id && w.ReturnTime == null);
            if (hasActive)
                return new WaybillResponse { Message = "У вас уже есть активный путевой лист", Code = "Busy" };

            var vehicle = await _context.Vehicles
                .Include(v => v.Maintenances)
                .Include(v => v.VehicleDocuments)
                    .ThenInclude(d => d.DocType)
                .FirstOrDefaultAsync(v => v.Id == request.VehicleId);
            if (vehicle == null || !vehicle.IsActive)
                return new WaybillResponse { Message = "Автомобиль недоступен", Code = "NoTech" };

            var vehicleBusy = await _context.Waybills.AnyAsync(w => w.VehicleId == vehicle.Id && w.ReturnTime == null);
            if (vehicleBusy)
                return new WaybillResponse { Message = "Автомобиль уже занят другим путевым листом", Code = "Busy" };

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var verifiedDocTypeIds = vehicle.VehicleDocuments
                .Where(d => d.IsActive && (d.EndDate == null || d.EndDate >= today))
                .Select(d => d.DocTypeId).ToList();

            var onMaintenance = vehicle.Maintenances.Any(m => m.IsDone == false);
            if (onMaintenance)
                return new WaybillResponse { Message = "Автомобиль находится на ТО", Code = "NoTech" };
            if (!verifiedDocTypeIds.Contains(3))
                return new WaybillResponse { Message = "Нет действующего ОСАГО", Code = "NoTech" };
            //if (!verifiedDocTypeIds.Contains(4))
            //    return new WaybillResponse { Message = "Нет действующей диагностической карты", Code = "NoTech" };
            if (!verifiedDocTypeIds.Contains(5))
                return new WaybillResponse { Message = "Нет действующего разрешения на такси", Code = "NoTech" };

            var medicalDocument = await _context.DriverDocuments
                .Include(d => d.DocType).Where(d => d.DriverId == driver.Id &&
                            d.IsVerified &&
                            d.DocTypeId == 3 &&
                            d.StartDate <= today &&
                            (d.EndDate == null || d.EndDate >= today))
                .OrderByDescending(d => d.EndDate)
                .FirstOrDefaultAsync();
            if (medicalDocument == null)
                return new WaybillResponse { Message = "Нет действующей медицинской справки", Code = "NoMed" };

            var now = DateTime.UtcNow;

            var waybill = new Waybill
            {
                DriverId = driver.Id,
                VehicleId = vehicle.Id,
                Number = $"ПЛ-{now:yyyyMMdd}-{vehicle.GovNumber}-{Guid.NewGuid().ToString()[..4].ToUpper()}",
                StartedAt = now,
                ReturnTime = null,
                TechComment = request.TechComment?.Trim() ?? "",
                MedcheckAt = now,
                MedcheckStateOk = true,
                //MedcheckComment = medcheckComment,
                FuelStartLiters = request.FuelStartLiters,
                FuelEndLiters = null
            };

            _context.Waybills.Add(waybill);
            await _context.SaveChangesAsync();

            waybill.Vehicle = vehicle;

            return new WaybillResponse
            {
                Success = true,
                Message = "Путевой лист создан",
                Code = "Ok",
                Waybill = ToDto(waybill)
            };
        }

        public async Task<WaybillResponse> RequestCloseAsync(int userId, RequestCloseWaybillRequest request)
        {
            var driver = await _context.DriverProfiles
                .FirstOrDefaultAsync(d => d.UserId == userId);
            if (driver == null)
                return new WaybillResponse { Message = "Водитель не найден", Code = "NoDriver" };

            var waybill = await _context.Waybills
                .Include(w => w.Vehicle)
                .Include(w => w.Shift)
                .FirstOrDefaultAsync(w => w.Id == request.WaybillId && w.DriverId == driver.Id);
            if (waybill == null)
                return new WaybillResponse { Message = "Путевой лист не найден", Code = "Error" };
            if (waybill.ReturnTime != null)
                return new WaybillResponse { Message = "Путевой лист уже закрыт", Code = "Closed" };
            if (waybill.Shift == null || waybill.Shift.ClosedAt != null)
                return new WaybillResponse { Message = "Смена не открыта или уже закрыта", Code = "Error" };
            if (request.FuelEndLiters < waybill.FuelStartLiters)
                return new WaybillResponse
                {
                    Message = "Остаток топлива не может быть меньше, чем на выезде",
                    Code = "Error"
                };

            var now = DateTime.UtcNow;
            waybill.FuelEndLiters = request.FuelEndLiters;
            waybill.Shift.ClosedAt = now;
            waybill.Shift.OrdersCount = await _context.Orders.CountAsync(o =>
                o.DriverId == driver.Id &&
                o.CancelledAt == null &&
                o.CreatedAt >= waybill.Shift.OpenedAt &&
                o.CreatedAt <= now);
            waybill.ReturnTime = now;

            await _context.SaveChangesAsync();

            return new WaybillResponse
            {
                Success = true,
                Message = "Смена закрыта",
                Code = "Ok",
                Waybill = ToDto(waybill)
            };
        }
    }
}
