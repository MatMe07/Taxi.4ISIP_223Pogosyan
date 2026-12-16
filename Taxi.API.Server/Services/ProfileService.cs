using Microsoft.EntityFrameworkCore;
using Taxi.API.Server.Models;
using Taxi.Core.Models.DB;

namespace Taxi.API.Server.Services
{
    public class ProfileService : BaseService
    {
        public ProfileService(TaxiBaseContext context) : base(context)
        {
        }

        public async Task<string> ChangePaymentMethod(int idClientProfile, int idPaymentMethod)
        {
            var clientProfile = await _context.ClientProfiles.FirstOrDefaultAsync(p => p.Id == idClientProfile);
            if (clientProfile == null) return "";
            var payMethods = await _context.PaymentMethods.FirstOrDefaultAsync(p => p.Id == idPaymentMethod);

            clientProfile.DefaultPaymentMethod = payMethods;

            await _context.SaveChangesAsync();
            return payMethods.Name;
        }

        public async  Task <UserStatsDto> GetBalanceAndOrderAsync(int userId)
        {
            var driver = await _context.DriverProfiles.FirstOrDefaultAsync(d=>d.UserId == userId);
            var balance = await _context.DriverPayouts.Where(d => d.DriverId == driver.Id).SumAsync(s=>s.Amount);
            return new UserStatsDto(balance, driver.Rating, driver.CountPoezdok);
        }

        public async Task<UserStatsDto> GetClientStatsAsync(int userId)
        {
            var client = await _context.ClientProfiles.FirstOrDefaultAsync(c => c.UserId == userId);
            if (client == null) return new UserStatsDto(0, 0,0);
            var count = await _context.Orders.CountAsync(o => o.ClientId == client.Id && o.StatusId == 4);
            return new UserStatsDto(0, client.Rating, count);
        }


    }
}
