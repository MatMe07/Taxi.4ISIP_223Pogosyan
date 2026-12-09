using Microsoft.EntityFrameworkCore;
using Taxi.API.Server.Models;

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

        public async  Task <(decimal, int)> GetBalanceAndOrderAsync(int userId)
        {
            var driver = await _context.DriverProfiles.FirstOrDefaultAsync(d=>d.UserId == userId);
            var balance = await _context.DriverPayouts.Where(d => d.DriverId == driver.Id).SumAsync(s=>s.Amount);
            return (balance, driver.CountPoezdok);
        }


    }
}
