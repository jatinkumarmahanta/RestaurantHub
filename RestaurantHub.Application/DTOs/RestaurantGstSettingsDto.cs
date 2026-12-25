
namespace RestaurantHub.Application.DTOs;

public class RestaurantGstSettingsDto
{
    public int RestaurantId { get; set; }

    public bool IsGstEnabled { get; set; }

    public decimal GstRate { get; set; }

    public string? Gstin { get; set; }
}
