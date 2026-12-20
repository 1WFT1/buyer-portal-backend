using BuyerPortal.Domain.Orders;

namespace BuyerPortal.UnitTests;

public class TrainingOrderTests
{
    [Fact]
    public void TrainingOrderHasNineOffersAndOnePendingItem()
    {
        using var stream = typeof(TrainingOrderTests).Assembly.GetManifestResourceStream("order.json")!;
        var data = System.Text.Json.JsonSerializer.Deserialize<Fixture>(stream, System.Text.Json.JsonSerializerOptions.Web)!;
        var order = new Order(data.Number, data.Payer, data.Items.Select(item =>
            new OrderItem(item.Id, item.ClientName, item.Quantity, item.Unit)));

        order.StartMatching();
        foreach (var item in data.Items.Where(item => item.Status == "matched"))
        {
            order.Match(item.Id, new SupplierOffer(item.SupplierName!, item.SupplierSku!,
                new Money(item.UnitPriceKopecks!.Value), item.ShippingEta));
            var matched = order.Items.Single(line => line.Id == item.Id);
            Assert.Equal(item.LineTotalKopecks, matched.LineTotal?.Kopecks);
        }

        Assert.Equal("853933", order.Number);
        Assert.Equal(10, order.Items.Count);
        Assert.Equal(9, order.MatchedCount);
        Assert.Equal(new Money(13_178_600), order.Total);
        var pending = Assert.Single(order.Items, item => item.Status == ItemStatus.Pending);
        Assert.Equal(10, pending.Id);
        Assert.Null(pending.LineTotal);
        var invoice = new Invoice(data.Invoice.Number, order);
        Assert.Equal(PaymentStatus.Unpaid, invoice.PaymentStatus);
        Assert.Equal(order.Total, invoice.Amount);
    }

    private record Fixture(string Number, Buyer Payer, Line[] Items, Document Invoice);
    private record Document(string Number);
    private record Line(int Id, string ClientName, int Quantity, string Unit, string Status,
        string? SupplierName, string? SupplierSku, long? UnitPriceKopecks, long? LineTotalKopecks, string? ShippingEta);
}
