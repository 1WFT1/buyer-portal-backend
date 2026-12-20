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

    public void RecordPayment(Money payment)
    {
        if (payment.Kopecks == 0 || payment.Kopecks > Amount.Kopecks - Paid.Kopecks)
            throw new ArgumentOutOfRangeException(nameof(payment));

        Paid += payment;
    }
}
