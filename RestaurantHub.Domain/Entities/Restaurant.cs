
namespace RestaurantHub.Domain.Entities;

public class Restaurant
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public string? Description { get; set; }

    public required string Address { get; set; }

    public string? PhoneNumber { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    // Identity user ID of the Manager who owns this restaurant.
    public string? ManagerId { get; set; }

    // GST configuration
    public bool IsGstEnabled { get; set; } = false;

    public decimal GstRate { get; set; } = 0;

    public string? Gstin { get; set; }

    public ICollection<MenuItem> MenuItems { get; set; }
        = new List<MenuItem>();

    public ICollection<Order> Orders { get; set; }
        = new List<Order>();

    public ICollection<RestaurantChef> Chefs { get; set; }
        = new List<RestaurantChef>();
}
