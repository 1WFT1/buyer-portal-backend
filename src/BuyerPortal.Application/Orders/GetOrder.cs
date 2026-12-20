using BuyerPortal.Domain.Orders;

namespace BuyerPortal.Application.Orders;

public sealed class GetOrder(IOrderReader orderReader)
{
    public async Task<OrderDetails?> ExecuteAsync(string orderNumber, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(orderNumber);
        cancellationToken.ThrowIfCancellationRequested();
        var requestedNumber = orderNumber.Trim();
        var snapshot = await orderReader.FindAsync(requestedNumber, cancellationToken);
        if (snapshot is null)
            return null;

        var (order, invoice) = snapshot;
        if (order.Number != requestedNumber || (invoice is not null && invoice.OrderNumber != order.Number))
            throw new InvalidOperationException("The order or invoice does not match the requested number.");

        var payer = order.Payer;
        return new OrderDetails(
            order.Number,
            new BuyerDetails(payer.Name, payer.Inn, payer.Kpp, payer.Address, payer.Email),
            order.Status,
            order.Items.OrderBy(item => item.Id).Select(MapItem).ToArray(),
            order.MatchedCount,
            order.Total?.InRubles(),
            order.Status is OrderStatus.Received or OrderStatus.Matching,
            invoice is null ? null : new InvoiceDetails(
                invoice.Number, invoice.Amount.InRubles(), invoice.Paid.InRubles(), invoice.PaymentStatus));
    }

    private static OrderItemDetails MapItem(OrderItem item) => new(
        item.Id,
        item.ClientName,
        item.Quantity,
        item.Unit,
        item.Status,
        item.Offer?.Name,
        item.Offer?.Sku,
        item.Offer?.UnitPrice.InRubles(),
        item.LineTotal?.InRubles(),
        item.Offer?.ShippingEta);
}

internal static class MoneyExtensions
{
    public static decimal InRubles(this Money amount) => amount.Kopecks / 100m;
}
