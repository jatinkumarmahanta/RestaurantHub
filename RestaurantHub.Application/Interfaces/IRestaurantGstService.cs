
using RestaurantHub.Application.DTOs;

namespace RestaurantHub.Application.Interfaces;

public interface IRestaurantGstService
{
    Task<RestaurantGstSettingsDto?> GetSettingsAsync(
        int restaurantId,
        string managerId);

    Task<RestaurantGstSettingsDto?> UpdateSettingsAsync(
        int restaurantId,
        string managerId,
        UpdateRestaurantGstRequest request);
}
