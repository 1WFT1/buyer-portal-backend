using System.Text.Json;
using BuyerPortal.Application.Invoices;
using BuyerPortal.Application.Orders;
using BuyerPortal.Domain.Orders;

namespace BuyerPortal.Infrastructure;

public sealed class TrainingCatalog : IOrderReader, IInvoiceStore
{
    private readonly TrainingOrder source;
    private readonly string invoicePath;

    public TrainingCatalog(string directory)
    {
        using var input = File.OpenRead(Path.Combine(directory, "order.json"));
        source = JsonSerializer.Deserialize<TrainingOrder>(input, JsonSerializerOptions.Web)
            ?? throw new InvalidDataException("Missing training order.");
        invoicePath = Path.Combine(directory, Path.GetFileName(source.Invoice.Filename));
    }

    internal string OrderNumber => source.Number;

    public Task<OrderSnapshot?> FindAsync(string orderNumber, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (orderNumber != source.Number)
            return Task.FromResult<OrderSnapshot?>(null);

        var order = new Order(source.Number, source.Payer, source.Items.Select(item =>
            new OrderItem(item.Id, item.ClientName, item.Quantity, item.Unit)));
        order.StartMatching();
        foreach (var item in source.Items.Where(item => item.Status == "matched"))
        {
            if (item.SupplierName is null || item.SupplierSku is null || item.UnitPriceKopecks is null)
                throw new InvalidDataException($"Missing supplier data for item {item.Id}.");

            order.Match(item.Id, new SupplierOffer(item.SupplierName, item.SupplierSku,
                new Money(item.UnitPriceKopecks.Value), item.ShippingEta));
        }

        if (order.Total?.Kopecks != source.TotalKopecks || order.MatchedCount != source.ProcessedCount
            || source.PaymentStatus != "unpaid" || source.Currency != "RUB")
            throw new InvalidDataException("Inconsistent training order.");

        var invoice = new Invoice(source.Invoice.Number, order);
        return Task.FromResult<OrderSnapshot?>(new OrderSnapshot(order, invoice));
    }

    public Task<Stream?> OpenPdfAsync(string orderNumber, string invoiceNumber, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (orderNumber != source.Number || invoiceNumber != source.Invoice.Number || !File.Exists(invoicePath))
            return Task.FromResult<Stream?>(null);

        return Task.FromResult<Stream?>(File.OpenRead(invoicePath));
    }

    private record TrainingOrder(string Number, Buyer Payer, TrainingItem[] Items, TrainingInvoice Invoice,
        long TotalKopecks, int ProcessedCount, string PaymentStatus, string Currency);
    private record TrainingInvoice(string Number, string Filename);
    private record TrainingItem(int Id, string ClientName, int Quantity, string Unit, string Status,
        string? SupplierName, string? SupplierSku, long? UnitPriceKopecks, string? ShippingEta);
}
