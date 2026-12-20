using BuyerPortal.Domain.Orders;

namespace BuyerPortal.Application.Orders;

public sealed class GetOrder(IOrderReader orderReader)
{
    public Task<OrderDetails?> ExecuteAsync(string orderNumber, CancellationToken cancellationToken = default) =>
        ExecuteAsync(orderNumber, OrderScenario.Current, cancellationToken);

    public async Task<OrderDetails?> ExecuteAsync(
        string orderNumber,
        OrderScenario scenario,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(orderNumber);
        if (!Enum.IsDefined(scenario))
            throw new ArgumentOutOfRangeException(nameof(scenario));

        cancellationToken.ThrowIfCancellationRequested();
        var requestedNumber = orderNumber.Trim();
        var snapshot = await orderReader.FindAsync(requestedNumber, cancellationToken);
        if (snapshot is null)
            return null;

        if (snapshot.Order.Number != requestedNumber ||
            (snapshot.Invoice is { } document && document.OrderNumber != requestedNumber))
            throw new InvalidOperationException("The order or invoice does not match the requested number.");

        var (order, invoice) = DemoOrder.Create(snapshot, scenario);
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
