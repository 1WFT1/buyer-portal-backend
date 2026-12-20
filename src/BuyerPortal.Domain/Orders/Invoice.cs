namespace BuyerPortal.Domain.Orders;

public enum PaymentStatus { Unpaid, PartiallyPaid, Paid }

public sealed class Invoice
{
    public string Number { get; }
    public string OrderNumber { get; }
    public Money Amount { get; }
    public Money Paid { get; private set; }

    public PaymentStatus PaymentStatus => Paid.Kopecks switch
    {
        0 => PaymentStatus.Unpaid,
        _ when Paid == Amount => PaymentStatus.Paid,
        _ => PaymentStatus.PartiallyPaid
    };

    public Invoice(string number, Order order)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(number);
        ArgumentNullException.ThrowIfNull(order);
        if (order.Status is not (OrderStatus.Matching or OrderStatus.Ready)
            || order.Total is not { Kopecks: > 0 } amount)
            throw new InvalidOperationException("An invoice requires an active order with a positive total.");

        Number = number.Trim();
        OrderNumber = order.Number;
        Amount = amount;
    }

    private Invoice(string number, string orderNumber, Money amount)
    {
        Number = number;
        OrderNumber = orderNumber;
        Amount = amount;
    }

    public static Invoice Restore(string number, string orderNumber, Money amount, Money paid)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(number);
        ArgumentException.ThrowIfNullOrWhiteSpace(orderNumber);
        ArgumentOutOfRangeException.ThrowIfZero(amount.Kopecks);

        var invoice = new Invoice(number, orderNumber, amount);
        if (paid.Kopecks > 0)
            invoice.RecordPayment(paid);

        return invoice;
    }

    public void RecordPayment(Money payment)
    {
        if (payment.Kopecks == 0 || payment.Kopecks > Amount.Kopecks - Paid.Kopecks)
            throw new ArgumentOutOfRangeException(nameof(payment));

        Paid += payment;
    }
}
