using RestaurantHub.Application.DTOs;
using RestaurantHub.Domain.Enums;

namespace RestaurantHub.Application.Interfaces;

public interface IManagerOrderService
{
    Task<List<OrderDto>> GetOrdersAsync(string managerId);

    Task<OrderDto?> UpdateStatusAsync(
        int orderId,
        string managerId,
        OrderStatus newStatus);
}