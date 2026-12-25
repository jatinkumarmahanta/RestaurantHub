
namespace RestaurantHub.Domain.Entities;

public class Invoice
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public string InvoiceNumber { get; set; } = string.Empty;

    public string CustomerId { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    public int RestaurantId { get; set; }

    public string RestaurantName { get; set; } = string.Empty;

    public string RestaurantAddress { get; set; } = string.Empty;

    public string? RestaurantPhoneNumber { get; set; }

    public string? Gstin { get; set; }

    public DateTime OrderDateUtc { get; set; }

    public DateTime GeneratedAtUtc { get; set; }

    public decimal Subtotal { get; set; }

    public bool IsGstEnabled { get; set; }

    public decimal GstRate { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal TotalAmount { get; set; }

    public Order? Order { get; set; }

    public ICollection<InvoiceItem> Items { get; set; }
        = new List<InvoiceItem>();
}
