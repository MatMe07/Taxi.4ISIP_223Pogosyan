using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Security.Claims;
using Taxi.API.Server.Services;
using Taxi.Core.Models.Order;

namespace Taxi.API.Server.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/order")]
    public class OrderController : ControllerBase
    {
        private readonly OrderService _orderService;

        public OrderController(OrderService orderService)
        {
            _orderService = orderService;
        }

        [HttpPost("createNewOrder")]
        public async Task<IActionResult> PostCreateNewOrderAsync(OrderRequest orderRequest)
        {
            var (isCreated, orderId) = await _orderService.CreateNewOrderAsync(
                orderRequest);
            return Ok(new OrderResponse
            {
                isCreated = isCreated,
                orderId = orderId
            });
        }

        [HttpPatch("closeOrder")]
        public async Task<IActionResult> PatchCancelOrderAsync([FromQuery] int orderId)
        {
            Debug.WriteLine(HttpContext.Request);
            await _orderService.CancelOrderAsync(orderId);
            return Ok();
        }

        [HttpPost("takeOrder")]
        public async Task<IActionResult> TakeOrderAsync([FromQuery] int orderId, [FromQuery] int driverId)
        {
            await _orderService.TakeOrderAsync(orderId, driverId);
            return Ok();
        }

        [HttpGet("allMyOrders")]
        public async Task<IActionResult> GetAllMyOrdersAsync()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdStr, out var userId) 
                || !int.TryParse(User.FindFirstValue(ClaimTypes.Role), out var roleId)) return BadRequest();
            return Ok(await _orderService.GetAllMyOrdersAsync(userId, roleId));
        }
    }
}
