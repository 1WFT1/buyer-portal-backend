using BuyerPortal.Application.Invoices;
using Microsoft.EntityFrameworkCore;

namespace BuyerPortal.Infrastructure;

internal sealed class PostgresInvoiceStore(PortalDbContext database) : IInvoiceStore
{
    public async Task<Stream?> OpenPdfAsync(string orderNumber, string invoiceNumber, CancellationToken cancellationToken)
    {
        var document = await database.Invoices
            .Where(invoice => invoice.OrderNumber == orderNumber && invoice.Number == invoiceNumber)
            .Select(invoice => invoice.Document)
            .SingleOrDefaultAsync(cancellationToken);

        return document is null ? null : new MemoryStream(document, writable: false);
    }
}
