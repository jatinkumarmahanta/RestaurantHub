using Microsoft.EntityFrameworkCore;
using RestaurantHub.Infrastructure.Persistence;
﻿using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantHub.Application.DTOs;
using RestaurantHub.Application.Interfaces;
using RestaurantHub.Domain.Entities;
using System.Security.Claims;

namespace RestaurantHub.API.Controllers;

[ApiController]
[Route("api/restaurants/{restaurantId:int}/menu-items")]
public class MenuItemsController : ControllerBase
{
    private readonly IMenuItemService _menuItemService;

    public MenuItemsController(IMenuItemService menuItemService)
    {
        _menuItemService = menuItemService;
    }

    // Manager can add menu items to their own restaurant.
    [Authorize(Roles = "Manager")]
    [HttpPost]
    public async Task<IActionResult> Create(
        int restaurantId,
        [FromBody] CreateMenuItemRequest request)
    {
        var managerId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(managerId))
        {
            return Unauthorized();
        }

        var menuItem = await _menuItemService.CreateAsync(
            restaurantId,
            request,
            managerId);

        if (menuItem == null)
        {
            return NotFound(new
            {
                message = "Restaurant not found or you do not own it."
            });
        }

        return CreatedAtAction(
            nameof(GetMenuItems),
            new { restaurantId },
            menuItem);
    }

    // Customers can browse available menu items.
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetMenuItems(int restaurantId, [FromServices] RestaurantDbContext db)
    {
        var manager = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (User.IsInRole("Manager") && !await db.Restaurants.AnyAsync(r => r.Id == restaurantId && r.ManagerId == manager)) return NotFound();
        var menuItems =
            await _menuItemService.GetAvailableByRestaurantAsync(
                restaurantId);

        return Ok(menuItems);
    }
    // Manager can update their own menu item.
    [Authorize(Roles = "Manager")]
    [HttpPut("{menuItemId:int}")]
    public async Task<IActionResult> Update(
        int restaurantId,
        int menuItemId,
        [FromBody] UpdateMenuItemRequest request)
    {
        var managerId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(managerId))
        {
            return Unauthorized();
        }

        var menuItem = await _menuItemService.UpdateAsync(
            restaurantId,
            menuItemId,
            request,
            managerId);

        if (menuItem == null)
        {
            return NotFound(new
            {
                message = "Menu item not found or you do not own this restaurant."
            });
        }

        return Ok(menuItem);
    }

    // Manager can change menu item availability.
    [Authorize(Roles = "Manager")]
    [HttpPatch("{menuItemId:int}/availability")]
    public async Task<IActionResult> UpdateAvailability(
        int restaurantId,
        int menuItemId,
        [FromBody] UpdateMenuItemAvailabilityRequest request)
    {
        var managerId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(managerId))
        {
            return Unauthorized();
        }

        var updated = await _menuItemService.UpdateAvailabilityAsync(
            restaurantId,
            menuItemId,
            request.IsAvailable,
            managerId);

        if (!updated)
        {
            return NotFound(new
            {
                message = "Menu item not found or you do not own this restaurant."
            });
        }

        return Ok(new
        {
            message = "Menu item availability updated successfully."
        });
    }

    // Manager can delete their own menu item.
    [Authorize(Roles = "Manager")]
    [HttpDelete("{menuItemId:int}")]
    public async Task<IActionResult> Delete(
        int restaurantId,
        int menuItemId)
    {
        var managerId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(managerId))
        {
            return Unauthorized();
        }

        var deleted = await _menuItemService.DeleteAsync(
            restaurantId,
            menuItemId,
            managerId);

        if (!deleted)
        {
            return NotFound(new
            {
                message = "Menu item not found or you do not own this restaurant."
            });
        }

        return NoContent();
    }
}