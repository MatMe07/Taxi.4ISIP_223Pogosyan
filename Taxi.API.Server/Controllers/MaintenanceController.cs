using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Taxi.API.Server.Services;
using Taxi.Core.Models.DB;

namespace Taxi.API.Server.Controllers
{
    [ApiController]
    [Route("api/maintenance")]
    [Authorize]
    public class MaintenanceController(MaintenanceService maintenanceService) : ControllerBase
    {
        private readonly MaintenanceService _maintenanceService = maintenanceService;

        [HttpGet("getAllMaintenance")]
        public async Task<IActionResult> GetAllMaintenanceAsync()
        {
            return Ok(await _maintenanceService.GetAllMaintenanceAsync());
        }

        [HttpGet("statuses")]
        public async Task<IActionResult> GetStatusesAsync()
        {
            return Ok(await _maintenanceService.GetStatusesAsync());
        }

        [HttpPost("addMaintenance")]
        public async Task<IActionResult> AddMaintenanceAsync([FromBody] MaintenanceDTO dto)
        {
            if (!TryGetUserId(out var userId)) return BadRequest();
            var result = await _maintenanceService.AddMaintenanceAsync(dto, userId);
            if (!result.IsSuccess) return BadRequest(result);
            return Ok(result);
        }

        [HttpPatch("updateMaintenance")]
        public async Task<IActionResult> UpdateMaintenanceAsync([FromBody] MaintenanceDTO dto)
        {
            if (!TryGetUserId(out var userId)) return BadRequest();
            var result = await _maintenanceService.UpdateMaintenanceAsync(dto, userId);
            if (!result.IsSuccess) return BadRequest(result);
            return Ok(result);
        }

        private bool TryGetUserId(out int userId)
        {
            return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
        }
    }
}
