using BuyerPortal.Domain.Orders;

namespace BuyerPortal.UnitTests;

public class InvoiceTests
{
    [Fact]
    public void InvoiceKeepsItsOriginalAmountWhenAnotherItemIsMatched()
    {
        var buyer = new Buyer("ООО Тест", "0000000000", "000000000", "Дом 0", "test@example.com");
        var order = new Order("1", buyer, [new(1, "Труба", 2, "шт."), new(2, "Муфта", 1, "шт.")]);
        Assert.Throws<InvalidOperationException>(() => new Invoice("A", order));
        order.StartMatching();
        order.Match(1, new SupplierOffer("Труба", "T", new Money(300)));
        var invoice = new Invoice("A", order);
        order.Match(2, new SupplierOffer("Муфта", "M", new Money(200)));

        Assert.Equal(new Money(800), order.Total);
        Assert.Equal(new Money(600), invoice.Amount);
        Assert.Equal(PaymentStatus.Unpaid, invoice.PaymentStatus);
        invoice.RecordPayment(new Money(100));
        Assert.Equal(PaymentStatus.PartiallyPaid, invoice.PaymentStatus);
        Assert.Throws<ArgumentOutOfRangeException>(() => invoice.RecordPayment(new Money(501)));
        Assert.Throws<ArgumentOutOfRangeException>(() => invoice.RecordPayment(new Money(0)));
        invoice.RecordPayment(new Money(500));
        Assert.Equal(PaymentStatus.Paid, invoice.PaymentStatus);
        Assert.Equal(OrderStatus.Matching, order.Status);
    }
}
