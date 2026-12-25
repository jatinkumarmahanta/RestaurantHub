using Microsoft.EntityFrameworkCore;
using RestaurantHub.Application.DTOs;
using RestaurantHub.Application.Interfaces;
using RestaurantHub.Domain.Entities;
using RestaurantHub.Infrastructure.Persistence;

namespace RestaurantHub.Infrastructure.Services;

public class MenuItemService : IMenuItemService
{
    private readonly RestaurantDbContext _context;

    public MenuItemService(RestaurantDbContext context)
    {
        _context = context;
    }

    public async Task<MenuItemDto?> CreateAsync(
        int restaurantId,
        CreateMenuItemRequest request,
        string managerId)
    {
        // Verify that this restaurant belongs to the logged-in Manager.
        var restaurantExists = await _context.Restaurants
            .AnyAsync(restaurant =>
                restaurant.Id == restaurantId &&
                restaurant.ManagerId == managerId);

        if (!restaurantExists)
        {
            return null;
        }

        var menuItem = new MenuItem
        {
            RestaurantId = restaurantId,
            Name = request.Name,
            Description = request.Description,
            Price = request.Price,
            Category = request.Category,
            ImageUrl = request.ImageUrl,
            IsAvailable = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        _context.MenuItems.Add(menuItem);

        await _context.SaveChangesAsync();

        return MapToDto(menuItem);
    }

    public async Task<IReadOnlyList<MenuItemDto>>
        GetAvailableByRestaurantAsync(int restaurantId)
    {
        return await _context.MenuItems
            .AsNoTracking()
            .Where(menuItem =>
                menuItem.RestaurantId == restaurantId &&
                menuItem.IsAvailable &&
                menuItem.Restaurant.IsActive)
            .Select(menuItem => new MenuItemDto
            {
                Id = menuItem.Id,
                RestaurantId = menuItem.RestaurantId,
                Name = menuItem.Name,
                Description = menuItem.Description,
                Price = menuItem.Price,
                Category = menuItem.Category,
                ImageUrl = menuItem.ImageUrl,
                IsAvailable = menuItem.IsAvailable,
                CreatedAtUtc = menuItem.CreatedAtUtc
            })
            .ToListAsync();
    }

    private static MenuItemDto MapToDto(MenuItem menuItem)
    {
        return new MenuItemDto
        {
            Id = menuItem.Id,
            RestaurantId = menuItem.RestaurantId,
            Name = menuItem.Name,
            Description = menuItem.Description,
            Price = menuItem.Price,
            Category = menuItem.Category,
            ImageUrl = menuItem.ImageUrl,
            IsAvailable = menuItem.IsAvailable,
            CreatedAtUtc = menuItem.CreatedAtUtc
        };
    }
    public async Task<MenuItemDto?> UpdateAsync(
    int restaurantId,
    int menuItemId,
    UpdateMenuItemRequest request,
    string managerId)
    {
        var menuItem = await _context.MenuItems
            .FirstOrDefaultAsync(item =>
                item.Id == menuItemId &&
                item.RestaurantId == restaurantId &&
                item.Restaurant.ManagerId == managerId);

        if (menuItem == null)
        {
            return null;
        }

        menuItem.Name = request.Name;
        menuItem.Description = request.Description;
        menuItem.Price = request.Price;
        menuItem.Category = request.Category;
        menuItem.ImageUrl = request.ImageUrl;

        await _context.SaveChangesAsync();

        return MapToDto(menuItem);
    }

    public async Task<bool> UpdateAvailabilityAsync(
        int restaurantId,
        int menuItemId,
        bool isAvailable,
        string managerId)
    {
        var menuItem = await _context.MenuItems
            .FirstOrDefaultAsync(item =>
                item.Id == menuItemId &&
                item.RestaurantId == restaurantId &&
                item.Restaurant.ManagerId == managerId);

        if (menuItem == null)
        {
            return false;
        }

        menuItem.IsAvailable = isAvailable;

        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<bool> DeleteAsync(
        int restaurantId,
        int menuItemId,
        string managerId)
    {
        var menuItem = await _context.MenuItems
            .FirstOrDefaultAsync(item =>
                item.Id == menuItemId &&
                item.RestaurantId == restaurantId &&
                item.Restaurant.ManagerId == managerId);

        if (menuItem == null)
        {
            return false;
        }

        _context.MenuItems.Remove(menuItem);

        await _context.SaveChangesAsync();

        return true;
    }
}