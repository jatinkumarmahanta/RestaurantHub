namespace RestaurantHub.Domain.Entities;

public class RestaurantChef
{
    public int RestaurantId { get; set; }

    public required string ChefId { get; set; }

    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;

    public Restaurant Restaurant { get; set; } = null!;
}