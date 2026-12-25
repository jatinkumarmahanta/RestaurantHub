
using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using RestaurantHub.Application.DTOs;
using RestaurantHub.Application.Interfaces;

namespace RestaurantHub.Infrastructure.Services;

public class InvoicePdfService : IInvoicePdfService
{
    private readonly IInvoiceService _invoiceService;

    static InvoicePdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public InvoicePdfService(IInvoiceService invoiceService)
    {
        _invoiceService = invoiceService;
    }

    public async Task<byte[]?> GenerateInvoicePdfAsync(
        int orderId,
        string customerId)
    {
        var invoice = await _invoiceService.GetInvoiceAsync(
            orderId,
            customerId);

        if (invoice == null)
            return null;

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(style =>
                    style.FontSize(10));

                page.Header()
                    .Column(column =>
                    {
                        column.Item()
                            .Text(invoice.RestaurantName)
                            .FontSize(24)
                            .Bold()
                            .FontColor(Colors.Blue.Darken2);

                        column.Item()
                            .Text(invoice.RestaurantAddress);

                        if (!string.IsNullOrWhiteSpace(
                            invoice.RestaurantPhoneNumber))
                        {
                            column.Item()
                                .Text($"Phone: {invoice.RestaurantPhoneNumber}");
                        }
                        if (!string.IsNullOrWhiteSpace(invoice.Gstin))
                        {
                            column.Item().Text($"GSTIN: {invoice.Gstin}");
                        }

                        column.Item()
                            .PaddingTop(15)
                            .LineHorizontal(1)
                            .LineColor(Colors.Grey.Lighten1);
                    });

                page.Content()
                    .PaddingVertical(20)
                    .Column(column =>
                    {
                        column.Spacing(12);

                        column.Item()
                            .Text("TAX INVOICE / ORDER INVOICE")
                            .FontSize(18)
                            .Bold();

                        column.Item().Row(row =>
                        {
                            row.RelativeItem().Column(left =>
                            {
                                left.Item().Text(
                                    $"Invoice Number: {invoice.InvoiceNumber}");

                                left.Item().Text(
                                    $"Order ID: {invoice.OrderId}");

                                left.Item().Text(
                                    $"Customer Name: {invoice.CustomerName}");
                            });

                            row.RelativeItem().AlignRight().Column(right =>
                            {
                                right.Item().Text(
                                    $"Order Date: {invoice.OrderDateUtc:dd MMM yyyy}");

                                right.Item().Text(
                                    $"Generated: {invoice.GeneratedAtUtc:dd MMM yyyy}");
                            });
                        });

                        column.Item().PaddingTop(10);

                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(4);
                                columns.RelativeColumn(1);
                                columns.RelativeColumn(1.5f);
                                columns.RelativeColumn(1.5f);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Element(HeaderCell)
                                    .Text("Item");

                                header.Cell().Element(HeaderCell)
                                    .AlignRight().Text("Qty");

                                header.Cell().Element(HeaderCell)
                                    .AlignRight().Text("Unit Price");

                                header.Cell().Element(HeaderCell)
                                    .AlignRight().Text("Amount");
                            });

                            foreach (var item in invoice.Items)
                            {
                                table.Cell().Element(BodyCell)
                                    .Text(item.ItemName);

                                table.Cell().Element(BodyCell)
                                    .AlignRight().Text(
                                        item.Quantity.ToString());

                                table.Cell().Element(BodyCell)
                                    .AlignRight().Text(
                                        FormatAmount(item.UnitPrice));

                                table.Cell().Element(BodyCell)
                                    .AlignRight().Text(
                                        FormatAmount(item.LineTotal));
                            }
                        });

                        column.Item()
                            .PaddingTop(15)
                            .AlignRight()
                            .Width(220)
                            .Column(totals =>
                            {
                                totals.Item().Row(row =>
                                {
                                    row.RelativeItem().Text("Subtotal");

                                    row.AutoItem().Text(
                                        FormatAmount(invoice.Subtotal));
                                });

                                if (invoice.IsGstEnabled)
                                {
                                    totals.Item().Row(row =>
                                    {
                                        row.RelativeItem().Text(
                                            $"GST ({invoice.GstRate:0.##}%)");

                                        row.AutoItem().Text(
                                            FormatAmount(invoice.TaxAmount));
                                    });
                                }
                                else
                                {
                                    totals.Item().Row(row =>
                                    {
                                        row.RelativeItem().Text("GST");

                                        row.AutoItem().Text("Not Applicable");
                                    });
                                }

                                totals.Item()
                                    .PaddingTop(5)
                                    .BorderTop(1)
                                    .BorderColor(Colors.Grey.Darken1)
                                    .PaddingTop(8)
                                    .Row(row =>
                                    {
                                        row.RelativeItem()
                                            .Text("Grand Total")
                                            .Bold()
                                            .FontSize(13);

                                        row.AutoItem()
                                            .Text(FormatAmount(
                                                invoice.TotalAmount))
                                            .Bold()
                                            .FontSize(13);
                                    });
                            });

                        column.Item()
                            .PaddingTop(30)
                            .AlignCenter()
                            .Text("Thank you for ordering with us!")
                            .FontSize(12)
                            .Italic();
                    });

                page.Footer()
                    .AlignCenter()
                    .Text(text =>
                    {
                        text.Span("RestaurantHub | Invoice ");
                        text.CurrentPageNumber();
                        text.Span(" of ");
                        text.TotalPages();
                    });
            });
        }).GeneratePdf();
    }

    private static string FormatAmount(decimal amount)
    {
        return amount.ToString(
            "C",
            CultureInfo.GetCultureInfo("en-IN"));
    }

    private static IContainer HeaderCell(IContainer container)
    {
        return container
            .Background(Colors.Blue.Darken2)
            .DefaultTextStyle(style =>
                style.FontColor(Colors.White).Bold())
            .Padding(8);
    }

    private static IContainer BodyCell(IContainer container)
    {
        return container
            .BorderBottom(1)
            .BorderColor(Colors.Grey.Lighten2)
            .Padding(8);
    }
}
