using BuyerPortal.Domain.Orders;

namespace BuyerPortal.Application.Orders;

public interface IOrderReader
{
    Task<OrderSnapshot?> FindAsync(string orderNumber, CancellationToken cancellationToken);
}

public sealed record OrderSnapshot(Order Order, Invoice? Invoice);
