using BuyerPortal.Domain.Orders;

namespace BuyerPortal.Infrastructure;

internal sealed class BuyerRecord
{
    public int Id { get; set; }
    public required string Name { get; init; }
    public required string Inn { get; init; }
    public required string Kpp { get; init; }
    public required string Address { get; init; }
    public required string Email { get; init; }
}

internal sealed class OrderRecord
{
    public required string Number { get; init; }
    public required BuyerRecord Buyer { get; init; }
    public OrderStatus Status { get; init; }
    public List<OrderItemRecord> Items { get; init; } = [];
    public InvoiceRecord? Invoice { get; init; }
}

internal sealed class OrderItemRecord
{
    public required string OrderNumber { get; init; }
    public int LineNumber { get; init; }
    public required string ClientName { get; init; }
    public int Quantity { get; init; }
    public required string Unit { get; init; }
    public bool IsUnavailable { get; init; }
    public SupplierOfferRecord? Offer { get; init; }
}

internal sealed class SupplierOfferRecord
{
    public required string OrderNumber { get; init; }
    public int LineNumber { get; init; }
    public required string Name { get; init; }
    public required string Sku { get; init; }
    public decimal UnitPrice { get; init; }
    public string? ShippingEta { get; init; }
}

internal sealed class InvoiceRecord
{
    public required string Number { get; init; }
    public required string OrderNumber { get; init; }
    public decimal Amount { get; init; }
    public decimal PaidAmount { get; init; }
    public required byte[] Document { get; init; }
}
