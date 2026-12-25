using RestaurantHub.Domain.Enums;

namespace RestaurantHub.Domain.Entities;

public class Order
{
    public int Id { get; set; }

    public string? AssignedChefId { get; set; }

    public int RestaurantId { get; set; }

    // Identity user ID of the customer.
    public required string CustomerId { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public decimal TotalAmount { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Restaurant Restaurant { get; set; } = null!;

    public ICollection<OrderItem> Items { get; set; }
        = new List<OrderItem>();
}