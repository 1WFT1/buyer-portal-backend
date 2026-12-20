using BuyerPortal.Domain.Orders;

namespace BuyerPortal.Application.Orders;

public sealed record OrderDetails(
    string Number,
    BuyerDetails Payer,
    OrderStatus Status,
    IReadOnlyList<OrderItemDetails> Items,
    int MatchedCount,
    decimal? TotalAmount,
    bool IsPreliminary,
    InvoiceDetails? Invoice)
{
    public string Currency => "RUB";
    public int TotalCount => Items.Count;
}

public sealed record BuyerDetails(string Name, string Inn, string Kpp, string Address, string Email);

public sealed record OrderItemDetails(
    int Id,
    string ClientName,
    int Quantity,
    string Unit,
    ItemStatus Status,
    string? SupplierName,
    string? SupplierSku,
    decimal? UnitPrice,
    decimal? LineTotal,
    string? ShippingEta);

public sealed record InvoiceDetails(
    string Number,
    decimal Amount,
    decimal PaidAmount,
    PaymentStatus PaymentStatus);
