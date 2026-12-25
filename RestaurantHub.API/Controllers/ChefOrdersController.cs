
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantHub.Application.Interfaces;
using RestaurantHub.Domain.Enums;

namespace RestaurantHub.API.Controllers;

[Route("api/chef/orders")]
[ApiController]
[Authorize(Roles = "Chef")]
public class ChefOrdersController : ControllerBase
{
    private readonly IChefOrderService _chefOrderService;

    public ChefOrdersController(IChefOrderService chefOrderService)
    {
        _chefOrderService = chefOrderService;
    }

    [HttpGet]
    public async Task<IActionResult> GetMyOrders()
    {
        var chefId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(chefId))
            return Unauthorized();

        var orders = await _chefOrderService.GetMyOrdersAsync(chefId);

        return Ok(orders);
    }

    [HttpPatch("{orderId:int}/start-preparing")]
    public async Task<IActionResult> StartPreparing(int orderId)
    {
        return await UpdateOrderStatus(orderId, OrderStatus.Preparing);
    }

    [HttpPatch("{orderId:int}/mark-ready")]
    public async Task<IActionResult> MarkReady(int orderId)
    {
        return await UpdateOrderStatus(orderId, OrderStatus.Ready);
    }

    private async Task<IActionResult> UpdateOrderStatus(
        int orderId,
        OrderStatus newStatus)
    {
        var chefId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(chefId))
            return Unauthorized();

        try
        {
            var result = await _chefOrderService.UpdateStatusAsync(
                orderId,
                chefId,
                newStatus);

            if (result == null)
                return NotFound("Order not found or access denied.");

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
