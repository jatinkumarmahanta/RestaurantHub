
using RestaurantHub.Application.DTOs;

namespace RestaurantHub.Application.Interfaces;

public interface IInvoiceService
{
    Task<InvoiceDto?> GetInvoiceAsync(
        int orderId,
        string customerId);
}
