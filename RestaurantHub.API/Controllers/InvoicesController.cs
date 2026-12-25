
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantHub.Application.Interfaces;

namespace RestaurantHub.API.Controllers;

[ApiController]
[Route("api/invoices")]
[Authorize(Roles = "Customer")]
public class InvoicesController : ControllerBase
{
    private readonly IInvoiceService _invoiceService;
    private readonly IInvoicePdfService _invoicePdfService;

    public InvoicesController(
        IInvoiceService invoiceService,
        IInvoicePdfService invoicePdfService)
    {
        _invoiceService = invoiceService;
        _invoicePdfService = invoicePdfService;
    }

    [HttpGet("orders/{orderId:int}")]
    public async Task<IActionResult> GetInvoice(int orderId)
    {
        var customerId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(customerId))
            return Unauthorized();

        var invoice = await _invoiceService.GetInvoiceAsync(
            orderId,
            customerId);

        if (invoice == null)
        {
            return NotFound(new
            {
                message = "Invoice not found or order is not completed."
            });
        }

        return Ok(invoice);
    }

    [HttpGet("orders/{orderId:int}/pdf")]
    public async Task<IActionResult> DownloadInvoicePdf(int orderId)
    {
        var customerId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(customerId))
            return Unauthorized();

        var pdfBytes =
            await _invoicePdfService.GenerateInvoicePdfAsync(
                orderId,
                customerId);

        if (pdfBytes == null)
        {
            return NotFound(new
            {
                message = "Invoice not found or order is not completed."
            });
        }

        return File(
            pdfBytes,
            "application/pdf",
            $"Invoice-{orderId:D6}.pdf");
    }
}
