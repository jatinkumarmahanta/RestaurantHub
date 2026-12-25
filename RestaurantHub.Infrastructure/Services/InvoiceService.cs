
using System.Data;
using Microsoft.EntityFrameworkCore;
using RestaurantHub.Application.DTOs;
using RestaurantHub.Application.Interfaces;
using RestaurantHub.Domain.Entities;
using RestaurantHub.Domain.Enums;
using RestaurantHub.Infrastructure.Persistence;

namespace RestaurantHub.Infrastructure.Services;

public class InvoiceService : IInvoiceService
{
    private readonly RestaurantDbContext _context;

    public InvoiceService(RestaurantDbContext context)
    {
        _context = context;
    }

    public async Task<InvoiceDto?> GetInvoiceAsync(
        int orderId,
        string customerId)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var existingInvoice = await _context.Invoices
            .AsNoTracking()
            .Include(i => i.Items)
            .FirstOrDefaultAsync(i =>
                i.OrderId == orderId &&
                i.CustomerId == customerId);

        if (existingInvoice != null)
        {
            await transaction.CommitAsync();
            return MapToDto(existingInvoice);
        }

        var order = await _context.Orders
            .AsNoTracking()
            .Include(o => o.Restaurant)
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o =>
                o.Id == orderId &&
                o.CustomerId == customerId &&
                o.Status == OrderStatus.Completed);

        if (order == null)
        {
            await transaction.CommitAsync();
            return null;
        }

        var customer = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == customerId);

        if (customer == null)
        {
            await transaction.CommitAsync();
            return null;
        }

        var restaurant = order.Restaurant;

        var subtotal = order.Items.Sum(item => item.LineTotal);

        var gstEnabled = restaurant.IsGstEnabled;
        var gstRate = gstEnabled ? restaurant.GstRate : 0m;

        var taxAmount = gstEnabled
            ? decimal.Round(
                subtotal * gstRate / 100m,
                2,
                MidpointRounding.AwayFromZero)
            : 0m;

        var invoice = new Invoice
        {
            OrderId = order.Id,
            InvoiceNumber = $"INV-{order.Id:D6}",

            CustomerId = customerId,
            CustomerName = customer.FullName,

            RestaurantId = restaurant.Id,
            RestaurantName = restaurant.Name,
            RestaurantAddress = restaurant.Address,
            RestaurantPhoneNumber = restaurant.PhoneNumber,
            Gstin = gstEnabled ? restaurant.Gstin : null,

            OrderDateUtc = order.CreatedAtUtc,
            GeneratedAtUtc = DateTime.UtcNow,

            Subtotal = subtotal,
            IsGstEnabled = gstEnabled,
            GstRate = gstRate,
            TaxAmount = taxAmount,
            TotalAmount = subtotal + taxAmount,

            Items = order.Items.Select(item => new InvoiceItem
            {
                ItemName = item.MenuItemName,
                UnitPrice = item.UnitPrice,
                Quantity = item.Quantity,
                LineTotal = item.LineTotal
            }).ToList()
        };

        _context.Invoices.Add(invoice);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return MapToDto(invoice);
    }

    private static InvoiceDto MapToDto(Invoice invoice)
    {
        return new InvoiceDto
        {
            InvoiceNumber = invoice.InvoiceNumber,

            OrderId = invoice.OrderId,
            RestaurantId = invoice.RestaurantId,

            RestaurantName = invoice.RestaurantName,
            RestaurantAddress = invoice.RestaurantAddress,
            RestaurantPhoneNumber = invoice.RestaurantPhoneNumber,
            Gstin = invoice.Gstin,

            CustomerId = invoice.CustomerId,
            CustomerName = invoice.CustomerName,

            OrderDateUtc = invoice.OrderDateUtc,
            GeneratedAtUtc = invoice.GeneratedAtUtc,

            Status = "Completed",

            Items = invoice.Items.Select(item => new InvoiceItemDto
            {
                ItemName = item.ItemName,
                UnitPrice = item.UnitPrice,
                Quantity = item.Quantity,
                LineTotal = item.LineTotal
            }).ToList(),

            Subtotal = invoice.Subtotal,
            IsGstEnabled = invoice.IsGstEnabled,
            GstRate = invoice.GstRate,
            TaxAmount = invoice.TaxAmount,
            TotalAmount = invoice.TotalAmount
        };
    }
}
