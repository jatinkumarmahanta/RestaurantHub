using RestaurantHub.Application.DTOs;

namespace RestaurantHub.Application.Interfaces;

public interface IMenuItemService
{
    Task<MenuItemDto?> CreateAsync(
        int restaurantId,
        CreateMenuItemRequest request,
        string managerId);

    Task<IReadOnlyList<MenuItemDto>> GetAvailableByRestaurantAsync(
        int restaurantId);

    Task<MenuItemDto?> UpdateAsync(
        int restaurantId,
        int menuItemId,
        UpdateMenuItemRequest request,
        string managerId);

    Task<bool> UpdateAvailabilityAsync(
        int restaurantId,
        int menuItemId,
        bool isAvailable,
        string managerId);

    Task<bool> DeleteAsync(
        int restaurantId,
        int menuItemId,
        string managerId);
}