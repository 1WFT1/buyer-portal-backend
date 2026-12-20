using BuyerPortal.Application.Orders;
using BuyerPortal.Domain.Orders;

namespace BuyerPortal.UnitTests;

public class GetOrderTests
{
    [Fact]
    public async Task ReturnsRublesAndPreservesMissingPrices()
    {
        var snapshot = OrderReaderStub.CreateSnapshot();
        var query = new GetOrder(new OrderReaderStub(snapshot));
        var details = Assert.IsType<OrderDetails>(await query.ExecuteAsync(" 853933 "));

        Assert.Equal("ООО Тест", details.Payer.Name);
        Assert.Equal(250.10m, details.TotalAmount);
        Assert.Equal(details.TotalAmount, details.Invoice!.Amount);
        Assert.Equal(125.05m, details.Items[0].UnitPrice);
        Assert.Equal("Труба ПВХ", details.Items[0].SupplierName);
        Assert.Equal("2 дня", details.Items[0].ShippingEta);
        Assert.Equal(ItemStatus.Pending, details.Items[1].Status);
        Assert.Null(details.Items[1].LineTotal);
        Assert.Null(details.Items[1].UnitPrice);
        Assert.True(details.IsPreliminary);
    }

    [Fact]
    public async Task RejectsAnInvoiceFromAnotherOrder()
    {
        var snapshot = OrderReaderStub.CreateSnapshot();
        var otherInvoice = OrderReaderStub.CreateSnapshot("123").Invoice;
        var query = new GetOrder(new OrderReaderStub(snapshot with { Invoice = otherInvoice }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => query.ExecuteAsync("853933"));
    }

    [Fact]
    public async Task HandlesMissingAndInvalidNumbersAndCancellation()
    {
        var query = new GetOrder(new OrderReaderStub(null));
        Assert.Null(await query.ExecuteAsync("missing"));
        await Assert.ThrowsAsync<ArgumentException>(() => query.ExecuteAsync(" "));
        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            query.ExecuteAsync("853933", new CancellationToken(canceled: true)));
    }
}
