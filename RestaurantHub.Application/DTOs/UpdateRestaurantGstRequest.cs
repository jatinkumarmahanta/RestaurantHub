
using System.ComponentModel.DataAnnotations;

namespace RestaurantHub.Application.DTOs;

public class UpdateRestaurantGstRequest
{
    public bool IsGstEnabled { get; set; }

    [Range(typeof(decimal), "0", "100")]
    public decimal GstRate { get; set; }

    [StringLength(15, MinimumLength = 15)]
    public string? Gstin { get; set; }
}
