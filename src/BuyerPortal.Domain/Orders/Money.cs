namespace BuyerPortal.Domain.Orders;

public readonly record struct Money
{
    public long Kopecks { get; }

    public Money(long kopecks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(kopecks);
        Kopecks = kopecks;
    }

    public static Money operator +(Money left, Money right) =>
        new(checked(left.Kopecks + right.Kopecks));

    public static Money operator *(Money price, int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(quantity);
        return new Money(checked(price.Kopecks * quantity));
    }
}
