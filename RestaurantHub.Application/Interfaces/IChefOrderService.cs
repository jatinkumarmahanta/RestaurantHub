using RestaurantHub.Application.DTOs;
using RestaurantHub.Domain.Enums;

namespace RestaurantHub.Application.Interfaces;

public interface IChefOrderService
{
    Task<List<OrderDto>> GetMyOrdersAsync(string chefId);

    Task<OrderDto?> UpdateStatusAsync(
        int orderId,
        string chefId,
        OrderStatus newStatus);
}