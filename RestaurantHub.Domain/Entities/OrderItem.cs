namespace RestaurantHub.Domain.Entities;

public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    // Nullable so historical order items survive menu-item deletion.
    public int? MenuItemId { get; set; }

    // Historical snapshot of the menu item.
    public required string MenuItemName { get; set; }

    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }

    public decimal LineTotal { get; set; }

    public Order Order { get; set; } = null!;

    public MenuItem? MenuItem { get; set; }
}