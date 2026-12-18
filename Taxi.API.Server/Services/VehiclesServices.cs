using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Taxi.API.Server.Models;
using Taxi.Core.Models.DB;
using static Taxi.API.Server.Services.GenerationFilesService;

namespace Taxi.API.Server.Services
{
    public class VehiclesServices(TaxiBaseContext context) : BaseService(context)
    {
        public List<VehicleDTO> GetAllVehiclesAsync()
        {
            var lstVehiclesDTO = new List<VehicleDTO>();
            var docsType = _context.VehicleDocumentTypes.ToList();

            foreach (var v in _context.Vehicles.Select(v => new {
                v.Id,
                Class = v.Class.Name,
                v.GovNumber,
                v.Brand,
                v.Year,
                v.IsActive,
                v.Model,
                v.Maintenances,
                v.VehicleDocuments,
                DocTypes = v.VehicleDocuments.Where(v => v.IsActive).Select(d => d.DocType)
            }))
            {
                var dop = docsType.Union(v.DocTypes).ToList();
                var TO = v.Maintenances.FirstOrDefault();
                //string dopusk = "";
                //if (!v.IsActive) dopusk = "Архив";
                //else if (dop == null)
                //{
                //    if (!(TO?.IsDone ?? true))
                //    {
                //        dopusk = "На ТО";
                //    }
                //}
                //else
                //{
                //    dopusk = dop.Name;
                //}
                lstVehiclesDTO.Add(new VehicleDTO
                {
                    Id = v.Id,
                    GovNumber = v.GovNumber,
                    Model = v.Model,
                    Brand = v.Brand,
                    Year = v.Year,
                    ClassName = v.Class,
                    IsActive = v.IsActive,
                    HasActiveMaintenance = TO?.IsDone ?? false,
                    HasOsago = v.DocTypes.Any(d=>d.Id == 3),
                    HasTechCheck = v.DocTypes.Any(d => d.Id == 4),
                    HasPermit = v.DocTypes.Any(d => d.Id == 5)

                });
            }

            return lstVehiclesDTO;
        }


        public async Task<List<VehicleClassDTO>> GetAllVehicleClassesAsync()
        {
            var lstClasses =
                _context.VehicleClasses.Select(vc => new VehicleClassDTO
                {
                    Id = vc.Id,
                    Name = vc.Name,
                }).ToList();
                ;
            return lstClasses;
        }

        public async Task<(string, bool)> AddVehicleAsync(VehicleDTO veh)
        {
            if (await _context.Vehicles.AnyAsync(v => v.GovNumber == veh.GovNumber))
                return ("Автомобиль с таким госномером уже существует.", false);

            await _context.Vehicles.AddAsync(new Vehicle
            {
                GovNumber = veh.GovNumber,
                Model = veh.Model,
                Brand = veh.Brand,
                ClassId = veh.ClassId,
                Year = veh.Year,
                
                IsActive = veh.IsActive,
            });
            await _context.SaveChangesAsync();

            return ("Автомобиль успешно добавлен.", true);
        }

        public async Task<(string, bool)> UpdateVehicleAsync(VehicleDTO veh)
        {
            var findVehicle = await _context.Vehicles.FirstOrDefaultAsync(v => v.GovNumber == veh.GovNumber);
            if (findVehicle == null) return ("Автомобиль с таким госномером не найден.", false);
            findVehicle.Model = veh.Model;
            findVehicle.Brand = veh.Brand;
            findVehicle.Year = veh.Year;
            findVehicle.IsActive = veh.IsActive;
            findVehicle.ClassId = veh.ClassId;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return ("Не удалось обновить данные автомобиля.", false);
            }
            return ("Данные автомобиля обновлены.", true);
        }

        public async Task<(string, bool)> DeleteVehicleAsync(int id)
        {
            var vehicle = await _context.Vehicles.FirstOrDefaultAsync(v => v.Id == id);
            if (vehicle == null)
                return ("Автомобиль с таким госномером не найден.", false);

            vehicle.IsActive = false;

            await _context.SaveChangesAsync();

            return ("Автомобиль удалён.", true);
        }

    }
}
