namespace BuyerPortal.Domain.Orders;

public sealed record SupplierOffer
{
    public string Name { get; }
    public string Sku { get; }
    public Money UnitPrice { get; }
    public string? ShippingEta { get; }

    public SupplierOffer(string name, string sku, Money unitPrice)
        : this(name, sku, unitPrice, null) { }

    public SupplierOffer(string name, string sku, Money unitPrice, string? shippingEta)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(sku);
        Name = name.Trim();
        Sku = sku.Trim();
        UnitPrice = unitPrice;
        ShippingEta = string.IsNullOrWhiteSpace(shippingEta) ? null : shippingEta.Trim();
    }
}
