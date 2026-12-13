using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Taxi.API.Server.Services;
using Taxi.Core.Models.DB;

namespace Taxi.API.Server.Controllers
{
    [ApiController]
    [Route("api/profile")]
    [Authorize]
    public class ProfileController:ControllerBase
    {

        private readonly ProfileService profileService;
        public ProfileController(ProfileService profileService)
        {
            this.profileService = profileService;
        }

        [HttpPatch("changePaymentMethod")]
        public async Task<IActionResult> ChangePaymentMethod([FromQuery] int idClientProfile, [FromQuery] int idPaymentMethod)
        {
            
            return Ok(await profileService.ChangePaymentMethod(idClientProfile, idPaymentMethod));
        }


        [HttpGet("driver/GetBalanceAndOrder")]
        public async Task<IActionResult> GetBalanceAndOrderAsync()
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return BadRequest();
            var (bal, count) = await profileService.GetBalanceAndOrderAsync(userId);
            return Ok(new DriverStatsDto(bal, count));
        }

        [HttpGet("client/GetStats")]
        public async Task<IActionResult> GetClientStatsAsync()
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return BadRequest();
            return Ok(await profileService.GetClientStatsAsync(userId));
        }
    }
}
