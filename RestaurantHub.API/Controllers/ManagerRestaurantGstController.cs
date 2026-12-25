
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantHub.Application.DTOs;
using RestaurantHub.Application.Interfaces;

namespace RestaurantHub.API.Controllers;

[ApiController]
[Route("api/manager/restaurants/{restaurantId:int}/gst")]
[Authorize(Roles = "Manager")]
public class ManagerRestaurantGstController : ControllerBase
{
    private readonly IRestaurantGstService _gstService;

    public ManagerRestaurantGstController(
        IRestaurantGstService gstService)
    {
        _gstService = gstService;
    }

    [HttpGet]
    public async Task<IActionResult> GetSettings(int restaurantId)
    {
        var managerId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(managerId))
            return Unauthorized();

        var settings = await _gstService.GetSettingsAsync(
            restaurantId,
            managerId);

        if (settings == null)
            return NotFound(new
            {
                message = "Restaurant not found."
            });

        return Ok(settings);
    }

    [HttpPut]
    public async Task<IActionResult> UpdateSettings(
        int restaurantId,
        UpdateRestaurantGstRequest request)
    {
        var managerId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(managerId))
            return Unauthorized();

        try
        {
            var settings = await _gstService.UpdateSettingsAsync(
                restaurantId,
                managerId,
                request);

            if (settings == null)
                return NotFound(new
                {
                    message = "Restaurant not found."
                });

            return Ok(settings);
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
