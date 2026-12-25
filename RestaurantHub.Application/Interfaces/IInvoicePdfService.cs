
namespace RestaurantHub.Application.Interfaces;

public interface IInvoicePdfService
{
    Task<byte[]?> GenerateInvoicePdfAsync(
        int orderId,
        string customerId);
}
