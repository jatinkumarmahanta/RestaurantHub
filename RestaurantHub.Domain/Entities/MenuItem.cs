namespace RestaurantHub.Domain.Entities;

public class MenuItem
{
    public int Id { get; set; }

    public int RestaurantId { get; set; }

    public required string Name { get; set; }

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public string? Category { get; set; }

    public string? ImageUrl { get; set; }

    public bool IsAvailable { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Restaurant Restaurant { get; set; } = null!;
}