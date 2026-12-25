using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantHub.Application.DTOs;
using RestaurantHub.Application.Interfaces;

namespace RestaurantHub.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RestaurantsController : ControllerBase
{
    private readonly IRestaurantService _restaurantService;

    public RestaurantsController(IRestaurantService restaurantService)
    {
        _restaurantService = restaurantService;
    }

    // Anyone can browse restaurants.
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        if (User.IsInRole("Manager")) return await GetMyRestaurants();
        var restaurants = await _restaurantService.GetAllAsync();

        return Ok(restaurants);
    }

    // Only Managers can view their own restaurants.
    [Authorize(Roles = "Manager")]
    [HttpGet("my-restaurants")]
    public async Task<IActionResult> GetMyRestaurants()
    {
        var managerId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(managerId))
        {
            return Unauthorized();
        }

        var restaurants = await _restaurantService.GetByManagerAsync(
            managerId);

        return Ok(restaurants);
    }
}