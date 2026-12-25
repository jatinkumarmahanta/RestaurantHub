
using Microsoft.EntityFrameworkCore;
using RestaurantHub.Application.DTOs;
using RestaurantHub.Application.Interfaces;
using RestaurantHub.Infrastructure.Persistence;

namespace RestaurantHub.Infrastructure.Services;

public class RestaurantGstService : IRestaurantGstService
{
    private readonly RestaurantDbContext _context;

    public RestaurantGstService(RestaurantDbContext context)
    {
        _context = context;
    }

    public async Task<RestaurantGstSettingsDto?> GetSettingsAsync(
        int restaurantId,
        string managerId)
    {
        var restaurant = await _context.Restaurants
            .AsNoTracking()
            .FirstOrDefaultAsync(r =>
                r.Id == restaurantId &&
                r.ManagerId == managerId);

        if (restaurant == null)
            return null;

        return MapToDto(restaurant);
    }

    public async Task<RestaurantGstSettingsDto?> UpdateSettingsAsync(
        int restaurantId,
        string managerId,
        UpdateRestaurantGstRequest request)
    {
        if (request.GstRate < 0 || request.GstRate > 100)
            throw new ArgumentException(
                "GST rate must be between 0 and 100.");

        if (request.IsGstEnabled && request.GstRate <= 0)
            throw new ArgumentException(
                "A positive GST rate is required when GST is enabled.");

        if (request.IsGstEnabled &&
            string.IsNullOrWhiteSpace(request.Gstin))
            throw new ArgumentException(
                "GSTIN is required when GST is enabled.");

        var restaurant = await _context.Restaurants
            .FirstOrDefaultAsync(r =>
                r.Id == restaurantId &&
                r.ManagerId == managerId);

        if (restaurant == null)
            return null;

        restaurant.IsGstEnabled = request.IsGstEnabled;
        restaurant.GstRate = request.IsGstEnabled
            ? request.GstRate
            : 0m;

        restaurant.Gstin = request.IsGstEnabled
            ? request.Gstin?.Trim().ToUpperInvariant()
            : null;

        await _context.SaveChangesAsync();

        return MapToDto(restaurant);
    }

    private static RestaurantGstSettingsDto MapToDto(
        RestaurantHub.Domain.Entities.Restaurant restaurant)
    {
        return new RestaurantGstSettingsDto
        {
            RestaurantId = restaurant.Id,
            IsGstEnabled = restaurant.IsGstEnabled,
            GstRate = restaurant.GstRate,
            Gstin = restaurant.Gstin
        };
    }
}
