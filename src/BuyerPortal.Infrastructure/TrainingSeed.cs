using BuyerPortal.Domain.Orders;
using Microsoft.EntityFrameworkCore;

namespace BuyerPortal.Infrastructure;

internal static class TrainingSeed
{
    public static async Task LoadAsync(PortalDbContext database, string directory, CancellationToken cancellationToken)
    {
        var catalog = new TrainingCatalog(directory);
        if (await database.Orders.AnyAsync(order => order.Number == catalog.OrderNumber, cancellationToken))
            return;

        var snapshot = await catalog.FindAsync(catalog.OrderNumber, cancellationToken);
        if (snapshot?.Invoice is not { } invoice)
            throw new InvalidDataException("The training order requires an invoice.");

        var order = snapshot.Order;
        await using var document = await catalog.OpenPdfAsync(order.Number, invoice.Number, cancellationToken)
            ?? throw new FileNotFoundException("Missing training invoice.");
        using var buffer = new MemoryStream();
        await document.CopyToAsync(buffer, cancellationToken);

        var payer = order.Payer;
        database.Orders.Add(new OrderRecord
        {
            Number = order.Number,
            Status = order.Status,
            Buyer = new BuyerRecord
            {
                Name = payer.Name,
                Inn = payer.Inn,
                Kpp = payer.Kpp,
                Address = payer.Address,
                Email = payer.Email
            },
            Items = order.Items.Select(item => MapItem(order.Number, item)).ToList(),
            Invoice = new InvoiceRecord
            {
                Number = invoice.Number,
                OrderNumber = order.Number,
                Amount = invoice.Amount.InRubles(),
                PaidAmount = invoice.Paid.InRubles(),
                Document = buffer.ToArray()
            }
        });
        await database.SaveChangesAsync(cancellationToken);
    }

    private static OrderItemRecord MapItem(string orderNumber, OrderItem item) => new()
    {
        OrderNumber = orderNumber,
        LineNumber = item.Id,
        ClientName = item.ClientName,
        Quantity = item.Quantity,
        Unit = item.Unit,
        IsUnavailable = item.Status == ItemStatus.Unavailable,
        Offer = item.Offer is null ? null : new SupplierOfferRecord
        {
            OrderNumber = orderNumber,
            LineNumber = item.Id,
            Name = item.Offer.Name,
            Sku = item.Offer.Sku,
            UnitPrice = item.Offer.UnitPrice.InRubles(),
            ShippingEta = item.Offer.ShippingEta
        }
    };
}
