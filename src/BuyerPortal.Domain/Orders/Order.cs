namespace BuyerPortal.Domain.Orders;

public enum OrderStatus { Received, Matching, Ready, Completed, Cancelled }

public sealed class Order
{
    private readonly Dictionary<int, OrderItem> items;

    public string Number { get; }
    public Buyer Payer { get; }
    public OrderStatus Status { get; private set; } = OrderStatus.Received;
    public IReadOnlyCollection<OrderItem> Items => items.Values;
    public int MatchedCount => Items.Count(item => item.Status == ItemStatus.Matched);
    public bool HasPendingItems => Items.Any(item => item.Status == ItemStatus.Pending);
    public Money? Total { get; private set; }

    public Order(string number, Buyer payer, IEnumerable<OrderItem> requestedItems)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(number);
        ArgumentNullException.ThrowIfNull(payer);
        ArgumentNullException.ThrowIfNull(requestedItems);

        Number = number.Trim();
        Payer = payer;
        items = requestedItems.ToDictionary(item => item.Id);
        if (items.Count == 0 || Items.Any(item => item.Status != ItemStatus.Pending))
            throw new ArgumentException("A new order requires pending items.", nameof(requestedItems));
    }

    public void StartMatching()
    {
        RequireStatus(OrderStatus.Received);
        Status = OrderStatus.Matching;
    }

    public void Match(int itemId, SupplierOffer offer)
    {
        RequireStatus(OrderStatus.Matching);
        var matched = items[itemId].Match(offer);
        var newTotal = (Total ?? default(Money)) + matched.LineTotal!.Value;
        items[itemId] = matched;
        Total = newTotal;
    }

    public void MarkUnavailable(int itemId)
    {
        RequireStatus(OrderStatus.Matching);
        items[itemId] = items[itemId].MarkUnavailable();
    }

    public void PublishOffer()
    {
        RequireStatus(OrderStatus.Matching);
        if (HasPendingItems || MatchedCount == 0)
            throw new InvalidOperationException("Resolve every item and match at least one before publishing.");

        Status = OrderStatus.Ready;
    }

    public void Complete()
    {
        RequireStatus(OrderStatus.Ready);
        Status = OrderStatus.Completed;
    }

    public void Cancel()
    {
        if (Status is OrderStatus.Completed or OrderStatus.Cancelled)
            throw new InvalidOperationException("The order is already closed.");

        Status = OrderStatus.Cancelled;
    }

    private void RequireStatus(OrderStatus expected)
    {
        if (Status != expected)
            throw new InvalidOperationException($"Expected {expected}, found {Status}.");
    }
}
