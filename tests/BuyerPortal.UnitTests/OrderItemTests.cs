using BuyerPortal.Domain.Orders;

namespace BuyerPortal.UnitTests;

public class OrderItemTests
{
    private readonly OrderItem item = new(1, "Труба", 8, "шт.");

    [Fact]
    public void MatchPreservesRequestAndCalculatesPriceInKopecks()
    {
        var offer = new SupplierOffer("Труба ПВХ", "A1", new Money(203801));
        var matched = item.Match(offer);

        Assert.Null(item.LineTotal);
        Assert.Equal("Труба", matched.ClientName);
        Assert.Equal(offer, matched.Offer);
        Assert.Null(offer.ShippingEta);
        Assert.Equal(new Money(1630408), matched.LineTotal);
        Assert.Throws<InvalidOperationException>(() => matched.MarkUnavailable());
    }

    [Fact]
    public void UnavailableItemHasNoPrice()
    {
        var unavailable = item.MarkUnavailable();
        Assert.Equal(ItemStatus.Unavailable, unavailable.Status);
        Assert.Null(unavailable.LineTotal);
    }

    [Fact]
    public void RejectsInvalidAmountsAndArithmeticOverflow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Money(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new OrderItem(1, "Труба", 0, "шт."));
        Assert.Throws<OverflowException>(() => new Money(long.MaxValue) * 2);
    }
}
