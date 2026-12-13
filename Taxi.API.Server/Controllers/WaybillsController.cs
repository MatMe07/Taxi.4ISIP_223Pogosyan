using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Taxi.API.Server.Services;
using Taxi.Core.Models.Waybill;

namespace Taxi.API.Server.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/waybill")]
    public class WaybillsController : ControllerBase
    {
        private readonly WaybillService _waybillService;

        public WaybillsController(WaybillService waybillService)
        {
            _waybillService = waybillService;
        }

        private bool TryGetUserId(out int userId)
        {
            return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
        }

        [HttpGet("my")]
        public async Task<IActionResult> GetMyAsync()
        {
            if (!TryGetUserId(out var userId)) return BadRequest();
            return Ok(await _waybillService.GetMyAsync(userId));
        }

        [HttpGet("available-vehicles")]
        public async Task<IActionResult> GetAvailableVehiclesAsync()
        {
            if (!TryGetUserId(out _)) return BadRequest();
            return Ok(await _waybillService.GetAvailableVehiclesAsync());
        }

        [HttpPost]
        public async Task<IActionResult> CreateAsync([FromBody] CreateWaybillRequest request)
        {
            if (!TryGetUserId(out var userId)) return BadRequest();
            var result = await _waybillService.CreateAsync(userId, request);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        [HttpPatch("request-close")]
        public async Task<IActionResult> RequestCloseAsync([FromBody] RequestCloseWaybillRequest request)
        {
            if (!TryGetUserId(out var userId)) return BadRequest();
            var result = await _waybillService.RequestCloseAsync(userId, request);
            return result.Success ? Ok(result) : BadRequest(result);
        }
    }
}
