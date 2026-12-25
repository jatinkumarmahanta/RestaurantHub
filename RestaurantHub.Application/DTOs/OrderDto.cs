
using RestaurantHub.Domain.Enums;

namespace RestaurantHub.Application.DTOs;

public class OrderDto
{
    public int Id { get; set; }

    public string? AssignedChefId { get; set; }

    public int RestaurantId { get; set; }

    public OrderStatus Status { get; set; }

    public decimal TotalAmount { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public List<OrderItemDto> Items { get; set; } = new();
}

public class OrderItemDto
{
    public int MenuItemId { get; set; }

    public string MenuItemName { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }

    public decimal LineTotal { get; set; }
}
