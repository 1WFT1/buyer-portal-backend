using BuyerPortal.Application.Invoices;
using BuyerPortal.Application.Orders;

namespace BuyerPortal.UnitTests;

public class DownloadInvoiceTests
{
    [Fact]
    public async Task OpensOnlyTheDocumentAssociatedWithTheDisplayedOrder()
    {
        var getOrder = new GetOrder(new OrderReaderStub(OrderReaderStub.CreateSnapshot()));
        var store = new InvoiceStoreStub();
        var download = new DownloadInvoice(getOrder, store);

        Assert.Null(await download.ExecuteAsync("853933", OrderScenario.Received));
        Assert.Null(store.Request);
        await using var document = await download.ExecuteAsync("853933");
        Assert.NotNull(document);
        Assert.Equal(("853933", "DEMO-853933"), store.Request);
    }

    private sealed class InvoiceStoreStub : IInvoiceStore
    {
        public (string OrderNumber, string InvoiceNumber)? Request { get; private set; }

        public Task<Stream?> OpenPdfAsync(string orderNumber, string invoiceNumber, CancellationToken cancellationToken)
        {
            Request = (orderNumber, invoiceNumber);
            return Task.FromResult<Stream?>(new MemoryStream());
        }
    }
}
