using BuyerPortal.Application.Orders;

namespace BuyerPortal.Application.Invoices;

public interface IInvoiceStore
{
    Task<Stream?> OpenPdfAsync(string orderNumber, string invoiceNumber, CancellationToken cancellationToken);
}

public sealed class DownloadInvoice(GetOrder getOrder, IInvoiceStore invoiceStore)
{
    public async Task<Stream?> ExecuteAsync(
        string orderNumber,
        OrderScenario scenario = OrderScenario.Current,
        CancellationToken cancellationToken = default)
    {
        var order = await getOrder.ExecuteAsync(orderNumber, scenario, cancellationToken);
        if (order?.Invoice is null)
            return null;

        return await invoiceStore.OpenPdfAsync(order.Number, order.Invoice.Number, cancellationToken);
    }
}
