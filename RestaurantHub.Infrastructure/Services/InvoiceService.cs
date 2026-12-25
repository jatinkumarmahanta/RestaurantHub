using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RestaurantHub.Application.DTOs;
using RestaurantHub.Application.Interfaces;
using RestaurantHub.Domain.Entities;
using RestaurantHub.Domain.Enums;
using RestaurantHub.Infrastructure.Persistence;

namespace RestaurantHub.Infrastructure.Services;

public class InvoiceService(RestaurantDbContext context, IServiceScopeFactory scopes) : IInvoiceService
{
    public async Task<InvoiceDto?> GetInvoiceAsync(int orderId, string customerId)
    {
        var strategy = context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<RestaurantDbContext>();
            await using var transaction =
                await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            // Re-read on every attempt, including after an uncertain commit.
            var invoice = await db.Invoices.AsNoTracking().Include(i => i.Items)
                .FirstOrDefaultAsync(i => i.OrderId == orderId && i.CustomerId == customerId);
            if (invoice == null)
                invoice = await CreateAsync(db, orderId, customerId);

            await transaction.CommitAsync();
            return invoice == null ? null : MapToDto(invoice);
        });
    }

    private static async Task<Invoice?> CreateAsync(RestaurantDbContext db, int orderId, string customerId)
    {
        var order = await db.Orders.AsNoTracking()
            .Include(o => o.Restaurant).Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.CustomerId == customerId &&
                o.Status == OrderStatus.Completed);
        if (order == null) return null;

        var customer = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == customerId);
        if (customer == null) return null;

        var restaurant = order.Restaurant;
        var subtotal = order.Items.Sum(item => item.LineTotal);
        var gstEnabled = restaurant.IsGstEnabled;
        var gstRate = gstEnabled ? restaurant.GstRate : 0m;
        var taxAmount = gstEnabled
            ? decimal.Round(subtotal * gstRate / 100m, 2, MidpointRounding.AwayFromZero)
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
        db.Invoices.Add(invoice);
        await db.SaveChangesAsync();
        return invoice;
    }

    private static InvoiceDto MapToDto(Invoice invoice) => new InvoiceDto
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
