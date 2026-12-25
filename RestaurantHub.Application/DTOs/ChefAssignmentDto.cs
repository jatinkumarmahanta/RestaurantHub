namespace RestaurantHub.Application.DTOs;

public class ChefAssignmentDto
{
    public int RestaurantId { get; set; }

    public string ChefId { get; set; } = string.Empty;

    public string? ChefName { get; set; }

    public string? Email { get; set; }

    public DateTime AssignedAtUtc { get; set; }
}