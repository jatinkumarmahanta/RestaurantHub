
namespace RestaurantHub.Application.DTOs;

public class InvoiceDto
{
    public string InvoiceNumber { get; set; } = string.Empty;

    public int OrderId { get; set; }

    public int RestaurantId { get; set; }

    public string RestaurantName { get; set; } = string.Empty;

    public string RestaurantAddress { get; set; } = string.Empty;

    public string? RestaurantPhoneNumber { get; set; }

    public string? Gstin { get; set; }

    public string CustomerId { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    public DateTime OrderDateUtc { get; set; }

    public DateTime GeneratedAtUtc { get; set; }

    public string Status { get; set; } = string.Empty;

    public List<InvoiceItemDto> Items { get; set; } = new();

    public decimal Subtotal { get; set; }

    public bool IsGstEnabled { get; set; }

    public decimal GstRate { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal TotalAmount { get; set; }
}

public class InvoiceItemDto
{
    public string ItemName { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }

    public decimal LineTotal { get; set; }
}
