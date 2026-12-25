
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantHub.Application.Interfaces;
using RestaurantHub.Domain.Enums;

namespace RestaurantHub.API.Controllers;

[ApiController]
[Route("api/manager/orders")]
[Authorize(Roles = "Manager")]
public class ManagerOrdersController : ControllerBase
{
    private readonly IManagerOrderService _managerOrderService;

    public ManagerOrdersController(
        IManagerOrderService managerOrderService)
    {
        _managerOrderService = managerOrderService;
    }

    [HttpGet]
    public async Task<IActionResult> GetOrders()
    {
        var managerId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(managerId))
        {
            return Unauthorized();
        }

        var orders = await _managerOrderService
            .GetOrdersAsync(managerId);

        return Ok(orders);
    }

    [HttpPatch("{id:int}/accept")]
    public async Task<IActionResult> AcceptOrder(int id)
    {
        return await UpdateOrderStatus(
            id,
            OrderStatus.Accepted);
    }

    [HttpPatch("{id:int}/reject")]
    public async Task<IActionResult> RejectOrder(int id)
    {
        return await UpdateOrderStatus(
            id,
            OrderStatus.Rejected);
    }

    [HttpPatch("{id:int}/complete")]
    public async Task<IActionResult> CompleteOrder(int id)
    {
        return await UpdateOrderStatus(
            id,
            OrderStatus.Completed);
    }

    private async Task<IActionResult> UpdateOrderStatus(
        int id,
        OrderStatus newStatus)
    {
        var managerId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(managerId))
        {
            return Unauthorized();
        }

        try
        {
            var order = await _managerOrderService.UpdateStatusAsync(
                id,
                managerId,
                newStatus);

            if (order == null)
            {
                return NotFound(new
                {
                    message = "Order not found."
                });
            }

            return Ok(order);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new
            {
                message = ex.Message
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
    }
}
