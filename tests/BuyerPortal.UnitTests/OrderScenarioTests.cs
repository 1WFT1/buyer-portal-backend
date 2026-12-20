using BuyerPortal.Application.Orders;
using BuyerPortal.Domain.Orders;

namespace BuyerPortal.UnitTests;

public class OrderScenarioTests
{
    [Fact]
    public async Task SwitchingScenariosPreservesTheOriginalOrderAndPayment()
    {
        var query = new GetOrder(new OrderReaderStub(OrderReaderStub.CreateSnapshot()));
        var received = await query.ExecuteAsync("853933", OrderScenario.Received);
        Assert.Equal(OrderStatus.Received, received!.Status);
        Assert.Null(received.Invoice);
        Assert.Null(received.TotalAmount);
        Assert.All(received.Items, item => Assert.Null(item.SupplierName));

        var paid = await query.ExecuteAsync("853933", OrderScenario.Paid);
        Assert.Equal(OrderStatus.Ready, paid!.Status);
        Assert.Equal(PaymentStatus.Paid, paid.Invoice!.PaymentStatus);
        Assert.Equal(paid.TotalAmount, paid.Invoice.PaidAmount);

        var ready = await query.ExecuteAsync("853933", OrderScenario.Ready);
        Assert.False(ready!.IsPreliminary);
        Assert.Equal(ItemStatus.Unavailable, ready.Items[1].Status);
        Assert.Equal(PaymentStatus.Unpaid, ready.Invoice!.PaymentStatus);

        var current = await query.ExecuteAsync("853933");
        Assert.Equal(OrderStatus.Matching, current!.Status);
        Assert.Equal(ItemStatus.Pending, current.Items[1].Status);
        Assert.Equal(PaymentStatus.Unpaid, current.Invoice!.PaymentStatus);
        Assert.Equal(current.TotalAmount, ready.TotalAmount);
    }

    [Fact]
    public async Task RejectsUnknownScenario()
    {
        var query = new GetOrder(new OrderReaderStub(OrderReaderStub.CreateSnapshot()));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            query.ExecuteAsync("853933", (OrderScenario)99));
    }
}
