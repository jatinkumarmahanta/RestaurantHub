using System.ComponentModel.DataAnnotations;

namespace RestaurantHub.Application.DTOs;

public class CreateMenuItemRequest
{
    [Required]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(typeof(decimal), "0.01", "999999.99")]
    public decimal Price { get; set; }

    [StringLength(100)]
    public string? Category { get; set; }

    [DishImage]
    public string? ImageUrl { get; set; }
}