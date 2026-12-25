using RestaurantHub.Application.DTOs;

namespace RestaurantHub.Application.Interfaces;

public interface IChefAssignmentService
{
    Task<ChefAssignmentDto?> AssignChefAsync(
        int restaurantId,
        string managerId,
        string chefId);

    Task<List<ChefAssignmentDto>> GetAssignedChefsAsync(
        int restaurantId,
        string managerId);

    Task<bool> RemoveChefAsync(
        int restaurantId,
        string managerId,
        string chefId);
}