using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Diagnostics;
using System.Security.Claims;
using Taxi.API.Server.Hubs;
using Taxi.API.Server.Models;
using Taxi.Core.Models;
using Taxi.Core.Models.DB;

namespace Taxi.API.Server.Services
{
    public class PoesdkaService(TaxiBaseContext context,IMemoryCache memoryCache) : BaseService(context)

    {
        private readonly IMemoryCache _cache = memoryCache;
        public async Task<RideResponse> TryToConnectAsync(int userID)
        {
            var driver = await _context.DriverProfiles.FirstOrDefaultAsync(d => d.UserId == userID);
            if (driver == null)
                return new RideResponse
                {
                    message = "Водитель не найден",
                    isAllowed = false,
                    code = RideResponseCode.NoDriver
                };
            Debug.WriteLine(driver.Id);

            var waybill = await _context.Waybills.Where(w => w.DriverId == driver.Id).OrderByDescending(w => w.Id)
                .Include(waybill => waybill.Shift).FirstOrDefaultAsync();

            if (waybill == null || waybill?.ReturnTime != null)
                return new RideResponse
                {
                    message = "Нет актуального путевого листа",
                    isAllowed = false,
                    code = RideResponseCode.NoWaybill
                };

            if (waybill.Shift?.ClosedAt != null)
            {
                waybill.ReturnTime = waybill.Shift.ClosedAt;
                if (waybill.Shift.OrdersCount == null)
                {
                    waybill.Shift.OrdersCount = await _context.Orders.CountAsync(o =>
                        o.DriverId == driver.Id && o.CancelledAt == null &&
                        o.CreatedAt >= waybill.Shift.OpenedAt && o.CreatedAt <= waybill.Shift.ClosedAt);
                }
                await _context.SaveChangesAsync();
                return new RideResponse
                {
                    message = "Нет актуального путевого листа",
                    isAllowed = false,
                    code = RideResponseCode.NoWaybill
                };
            }
            var endWaybill = new DateTimeOffset( waybill.StartedAt.Add(TimeSpan.FromHours(24)));
            var now = DateTimeOffset.UtcNow;
            if (now >= endWaybill)
            {
                waybill.ReturnTime = endWaybill.DateTime;
                Debug.WriteLine(endWaybill);
                var shift = waybill.Shift;
                if (shift != null)
                {
                    shift.ClosedAt = now.DateTime;
                    shift.OrdersCount = await _context.Orders.CountAsync(o => o.DriverId == driver.Id && o.CancelledAt == null && o.CreatedAt >= shift.OpenedAt && o.CreatedAt <= now);
                }

                await _context.SaveChangesAsync();
                return new RideResponse
                {
                    message = "Путевой лист истек. Создайте новый путевой лист",
                    isAllowed = false,
                    code = RideResponseCode.Expired
                };

            }

            if (!waybill.MedcheckStateOk )
                return new RideResponse
                {
                    message = "Не пройден медосмотр",
                    isAllowed = false,
                    code = RideResponseCode.NoMed
                };
            if (waybill?.Shift is null)
            {
                var shiftNew = new Shift
                {
                    Waybill = waybill,
                    OpenedAt = DateTime.UtcNow
                };
                _context.Shifts.Add(shiftNew);
                await _context.SaveChangesAsync();
            }
            else
            {
                if ( waybill?.Shift.ClosedAt is not null)
                {
                    return new RideResponse
                    {
                        message = "Смена закрыта",
                        isAllowed = false,
                        code = RideResponseCode.ShiftClosed
                    };
                }

            }


            return new RideResponse
            {
                message = "Ok",
                isAllowed = true,
                code = RideResponseCode.Ok
            };
        }

        public Task<List<PoezdkaDTO>> GetAllPoezdkasAsync()
        {
            var lstClasses =
                _context.Poezdkas.Include(o=>o.Order).Select(vc => new PoezdkaDTO
                {
                    OrderId = vc.OrderId,
                    //DriverId = vc.Order.DriverId,
                    VehicleId = vc.VehicleId,
                    VehicleGosNumber = vc.Vehicle.GovNumber,
                    StartedAt = vc.StartedAt,
                    FinishedAt = vc.FinishedAt,
                    DriverEarning= vc.DriverEarning,
                    VehicleClassName=vc.Vehicle.Class.Name,
                    OrderEarning=vc.Order.PaymentAmount
                }).ToList();
            ;
            return Task.FromResult(lstClasses);
        }

        public async Task AsscessPoezkdaAsync(int orderId, int userId, int roleId, int rating)
        {
            var groupName = $"order:{orderId}";

            var order = await _context.Orders.Include(d => d.Driver).Include(c=>c.Client).Include(p=>p.Poezdka).FirstOrDefaultAsync(o => o.Id == orderId);
            var poezdkaRating = new PoezdkaRating
            {
                PoezdkaId = order.Poezdka.Id,
                RatedByUserId = userId,
                RatedUserId = roleId == 2 ? order.Client.UserId : order.Driver.UserId,
                Score = rating,
                CreatedAt = order.CreatedAt
            };
            _context.PoezdkaRatings.Add(poezdkaRating);
            await _context.SaveChangesAsync();

            _cache.Remove(groupName);
        }
    }
}
