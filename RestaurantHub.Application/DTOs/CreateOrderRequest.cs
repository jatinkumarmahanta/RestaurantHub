
using System.ComponentModel.DataAnnotations;

namespace RestaurantHub.Application.DTOs;

public class CreateOrderRequest
{
    [Range(1, int.MaxValue)]
    public int RestaurantId { get; set; }

    [Required]
    [MinLength(1)]
    public List<CreateOrderItemRequest> Items { get; set; } = new();
}

public class CreateOrderItemRequest
{
    [Range(1, int.MaxValue)]
    public int MenuItemId { get; set; }

    [Range(1, 100)]
    public int Quantity { get; set; }
}
