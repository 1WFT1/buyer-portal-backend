namespace BuyerPortal.Domain.Orders;

public enum ItemStatus { Pending, Matched, Unavailable }

public sealed record OrderItem
{
    public int Id { get; }
    public string ClientName { get; }
    public int Quantity { get; }
    public string Unit { get; }
    public ItemStatus Status { get; private init; }
    public SupplierOffer? Offer { get; private init; }
    public Money? LineTotal => Offer?.UnitPrice * Quantity;

    public OrderItem(int id, string clientName, int quantity, string unit)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(clientName);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        ArgumentException.ThrowIfNullOrWhiteSpace(unit);
        Id = id;
        ClientName = clientName.Trim();
        Quantity = quantity;
        Unit = unit.Trim();
    }

    public OrderItem Match(SupplierOffer offer)
    {
        ArgumentNullException.ThrowIfNull(offer);
        EnsurePending();
        return this with { Status = ItemStatus.Matched, Offer = offer };
    }

    public OrderItem MarkUnavailable()
    {
        EnsurePending();
        return this with { Status = ItemStatus.Unavailable };
    }

    private void EnsurePending()
    {
        if (Status != ItemStatus.Pending)
            throw new InvalidOperationException("The item has already been processed.");
    }
}
