using BuyerPortal.Application.Orders;
using BuyerPortal.Domain.Orders;

namespace BuyerPortal.UnitTests;

internal sealed class OrderReaderStub(OrderSnapshot? snapshot) : IOrderReader
{
    public Task<OrderSnapshot?> FindAsync(string orderNumber, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(snapshot);
    }

    public static OrderSnapshot CreateSnapshot(string orderNumber = "853933")
    {
        var payer = new Buyer("ООО Тест", "0000000000", "000000000", "Дом 0", "buyer@example.com");
        var order = new Order(orderNumber, payer, [new(1, "Труба", 2, "шт."), new(2, "Муфта", 1, "шт.")]);
        order.StartMatching();
        order.Match(1, new SupplierOffer("Труба ПВХ", "T1", new Money(12505), "2 дня"));
        return new OrderSnapshot(order, new Invoice("DEMO-" + orderNumber, order));
    }
}
