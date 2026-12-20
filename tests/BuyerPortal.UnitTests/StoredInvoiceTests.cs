using BuyerPortal.Domain.Orders;

namespace BuyerPortal.UnitTests;

public class StoredInvoiceTests
{
    [Fact]
    public void RestoresOriginalInvoiceAmountAndPartialPayment()
    {
        var invoice = Invoice.Restore("A", "853933", Money.FromRubles(250.10m), Money.FromRubles(100.05m));

        Assert.Equal(25010, invoice.Amount.Kopecks);
        Assert.Equal(100.05m, invoice.Paid.InRubles());
        Assert.Equal(PaymentStatus.PartiallyPaid, invoice.PaymentStatus);
    }

    [Fact]
    public void RejectsOverpaymentAndLossOfPrecision()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Money.FromRubles(0.001m));
        Assert.Throws<ArgumentOutOfRangeException>(() => Invoice.Restore("A", "853933", new Money(99), new Money(100)));
    }
}
