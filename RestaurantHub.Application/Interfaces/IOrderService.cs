
using RestaurantHub.Application.DTOs;

namespace RestaurantHub.Application.Interfaces;

public interface IOrderService
{
    Task<OrderDto?> CreateAsync(
        CreateOrderRequest request,
        string customerId);
    Task<List<OrderDto>> GetMyOrdersAsync(
        string customerId);

    Task<OrderDto?> GetByIdAsync(int orderId, string customerId);
    Task<OrderDto?> CancelAsync(int orderId, string customerId);
}
