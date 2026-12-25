using RestaurantHub.Application.DTOs;

namespace RestaurantHub.Application.Interfaces;

public interface IRestaurantService
{
    Task<RestaurantDto> CreateAsync(
        CreateRestaurantRequest request,
        string managerId);

    Task<IReadOnlyList<RestaurantDto>> GetAllAsync();

    Task<IReadOnlyList<RestaurantDto>> GetByManagerAsync(
        string managerId);
}