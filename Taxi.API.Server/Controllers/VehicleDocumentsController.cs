using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Taxi.API.Server.Services;
using Taxi.Core.Models.DB;

namespace Taxi.API.Server.Controllers
{
    [ApiController]
    [Route("api/vehicleDocument")]
    [Authorize]
    public class VehicleDocumentsController(VehicleDocumentsService vehicleDocumentsService) : ControllerBase
    {
        [HttpGet("getAllVehicleDocuments")]
        public async Task<IActionResult> GetAllAsync()
        {
            return Ok(await vehicleDocumentsService.GetAllAsync());
        }

        [HttpGet("documentTypes")]
        public async Task<IActionResult> GetTypesAsync()
        {
            return Ok(await vehicleDocumentsService.GetTypesAsync());
        }

        [HttpPost("addVehicleDocument")]
        public async Task<IActionResult> AddAsync([FromBody] VehicleDocumentDTO dto)
        {
            if (!TryGetUserId(out var userId)) return BadRequest();
            var result = await vehicleDocumentsService.AddAsync(dto, userId);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpPatch("updateVehicleDocument")]
        public async Task<IActionResult> UpdateAsync([FromBody] VehicleDocumentDTO dto)
        {
            if (!TryGetUserId(out var userId)) return BadRequest();
            var result = await vehicleDocumentsService.UpdateAsync(dto, userId);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpDelete("deleteVehicleDocument/{id:int}")]
        public async Task<IActionResult> DeleteAsync(int id)
        {
            if (!TryGetUserId(out var userId)) return BadRequest();
            var result = await vehicleDocumentsService.DeleteAsync(id, userId);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        private bool TryGetUserId(out int userId)
        {
            return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
        }
    }
}
