using BuyerPortal.Domain.Orders;

namespace BuyerPortal.Application.Orders;

public enum OrderScenario { Current, Received, Ready, Paid }

internal static class DemoOrder
{
    public static OrderSnapshot Create(OrderSnapshot source, OrderScenario scenario)
    {
        if (scenario == OrderScenario.Current)
            return source;

        var requestedItems = source.Order.Items.Select(item =>
            new OrderItem(item.Id, item.ClientName, item.Quantity, item.Unit));
        var order = new Order(source.Order.Number, source.Order.Payer, requestedItems);
        if (scenario == OrderScenario.Received)
            return new OrderSnapshot(order, null);

        // Only the quoted items are included in the training PDF.
        order.StartMatching();
        foreach (var item in source.Order.Items)
        {
            if (item.Offer is { } offer)
                order.Match(item.Id, offer);
            else
                order.MarkUnavailable(item.Id);
        }

        order.PublishOffer();
        var originalInvoice = source.Invoice;
        if (originalInvoice is null || originalInvoice.Amount != order.Total)
            throw new InvalidOperationException("The demo requires an invoice covering the quoted items.");

        var invoice = new Invoice(originalInvoice.Number, order);
        if (scenario == OrderScenario.Paid)
            invoice.RecordPayment(invoice.Amount);

        return new OrderSnapshot(order, invoice);
    }
}
