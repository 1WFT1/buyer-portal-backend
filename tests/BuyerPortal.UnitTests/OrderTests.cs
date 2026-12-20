using BuyerPortal.Domain.Orders;

namespace BuyerPortal.UnitTests;

public class OrderTests
{
    private static readonly Buyer Buyer = new("ООО Тест", "0000000000", "000000000", "Дом 0", "test@example.com");
    private static readonly SupplierOffer Offer = new("Труба", "T1", new Money(300));
    private readonly Order order = new("1", Buyer, [new(1, "Труба", 2, "шт."), new(2, "Муфта", 1, "шт.")]);

    [Fact]
    public void PublishingRequiresEveryItemToBeResolved()
    {
        Assert.Null(order.Total);
        Assert.Throws<InvalidOperationException>(() => order.Match(1, Offer));
        order.StartMatching();
        order.Match(1, Offer);
        Assert.Throws<InvalidOperationException>(order.PublishOffer);
        Assert.Throws<InvalidOperationException>(() => order.Match(1, Offer));
        order.MarkUnavailable(2);
        order.PublishOffer();

        Assert.Equal(OrderStatus.Ready, order.Status);
        Assert.Equal(new Money(600), order.Total);
        Assert.Equal(1, order.MatchedCount);
        order.Complete();
        Assert.Throws<InvalidOperationException>(order.Cancel);
    }

    [Fact]
    public void OrderWithoutOffersCanOnlyBeCancelledAfterMatching()
    {
        order.StartMatching();
        order.MarkUnavailable(1);
        order.MarkUnavailable(2);
        Assert.Throws<InvalidOperationException>(order.PublishOffer);
        order.Cancel();
        Assert.Throws<InvalidOperationException>(order.StartMatching);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }

    [Fact]
    public void OverflowLeavesItemAndTotalUnchanged()
    {
        order.StartMatching();
        order.Match(1, Offer);
        var excessive = new SupplierOffer("Муфта", "M", new Money(long.MaxValue));
        Assert.Throws<OverflowException>(() => order.Match(2, excessive));
        Assert.True(order.HasPendingItems);
        Assert.Equal(new Money(600), order.Total);
    }

    [Fact]
    public void RejectsEmptyOrdersAndDuplicateItemIds()
    {
        var item = new OrderItem(1, "Труба", 1, "шт.");
        Assert.Throws<ArgumentException>(() => new Order("1", Buyer, []));
        Assert.Throws<ArgumentException>(() => new Order("1", Buyer, [item, item]));
    }
}
