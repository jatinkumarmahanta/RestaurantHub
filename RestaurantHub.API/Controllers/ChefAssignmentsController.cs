using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantHub.Application.Interfaces;

namespace RestaurantHub.API.Controllers;

[Route("api/manager/restaurants/{restaurantId:int}/chefs")]
[ApiController]
[Authorize(Roles = "Manager")]
public class ChefAssignmentsController : ControllerBase
{
    private readonly IChefAssignmentService _chefAssignmentService;

    public ChefAssignmentsController(
        IChefAssignmentService chefAssignmentService)
    {
        _chefAssignmentService = chefAssignmentService;
    }

    // POST: api/manager/restaurants/3/chefs/{chefId}
    [HttpPost("{chefId}")]
    public async Task<IActionResult> AssignChef(
        int restaurantId,
        string chefId)
    {
        var managerId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(managerId))
            return Unauthorized();

        try
        {
            var result = await _chefAssignmentService.AssignChefAsync(
                restaurantId,
                managerId,
                chefId);

            if (result == null)
                return NotFound("Restaurant not found or access denied.");

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // GET: api/manager/restaurants/3/chefs
    [HttpGet]
    public async Task<IActionResult> GetAssignedChefs(int restaurantId)
    {
        var managerId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(managerId))
            return Unauthorized();

        var result = await _chefAssignmentService.GetAssignedChefsAsync(
            restaurantId,
            managerId);

        return Ok(result);
    }

    // DELETE: api/manager/restaurants/3/chefs/{chefId}
    [HttpDelete("{chefId}")]
    public async Task<IActionResult> RemoveChef(
        int restaurantId,
        string chefId)
    {
        var managerId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(managerId))
            return Unauthorized();

        bool removed;
        try
        {
            removed = await _chefAssignmentService.RemoveChefAsync(
            restaurantId,
            managerId,
            chefId);

        }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
        if (!removed)
            return NotFound("Restaurant or chef assignment not found.");

        return Ok(new { message = "Chef assignment removed successfully." });
    }
}