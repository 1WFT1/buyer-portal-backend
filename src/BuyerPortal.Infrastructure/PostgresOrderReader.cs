using BuyerPortal.Application.Orders;
using BuyerPortal.Domain.Orders;
using Microsoft.EntityFrameworkCore;

namespace BuyerPortal.Infrastructure;

internal sealed class PostgresOrderReader(PortalDbContext database) : IOrderReader
{
    public async Task<OrderSnapshot?> FindAsync(string orderNumber, CancellationToken cancellationToken)
    {
        var storedOrder = await database.Orders.AsNoTracking()
            .Where(order => order.Number == orderNumber)
            .Select(order => new
            {
                order.Number,
                order.Status,
                order.Buyer,
                Items = order.Items.Select(item => new
                {
                    item.LineNumber, item.ClientName, item.Quantity, item.Unit,
                    item.IsUnavailable, item.Offer
                }).ToList(),
                Invoice = order.Invoice == null ? null : new
                {
                    order.Invoice.Number, order.Invoice.Amount, order.Invoice.PaidAmount
                }
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (storedOrder is null)
            return null;

        var buyer = storedOrder.Buyer;
        var payer = new Buyer(buyer.Name, buyer.Inn, buyer.Kpp, buyer.Address, buyer.Email);
        var order = new Order(storedOrder.Number, payer, storedOrder.Items.Select(item =>
            new OrderItem(item.LineNumber, item.ClientName, item.Quantity, item.Unit)));

        if (storedOrder.Status != OrderStatus.Received)
        {
            order.StartMatching();
            foreach (var item in storedOrder.Items)
            {
                if (item.Offer is { } offer)
                    order.Match(item.LineNumber, new SupplierOffer(offer.Name, offer.Sku,
                        Money.FromRubles(offer.UnitPrice), offer.ShippingEta));
                else if (item.IsUnavailable)
                    order.MarkUnavailable(item.LineNumber);
            }

            if (storedOrder.Status is OrderStatus.Ready or OrderStatus.Completed)
                order.PublishOffer();
            if (storedOrder.Status == OrderStatus.Completed)
                order.Complete();
            if (storedOrder.Status == OrderStatus.Cancelled)
                order.Cancel();
        }

        var invoice = storedOrder.Invoice is { } document
            ? Invoice.Restore(document.Number, order.Number,
                Money.FromRubles(document.Amount), Money.FromRubles(document.PaidAmount))
            : null;
        return new OrderSnapshot(order, invoice);
    }
}
