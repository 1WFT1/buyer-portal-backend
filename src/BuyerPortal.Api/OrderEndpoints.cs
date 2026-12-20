using BuyerPortal.Application.Invoices;
using BuyerPortal.Application.Orders;

namespace BuyerPortal.Api;

internal static class OrderEndpoints
{
    public static void MapOrderEndpoints(this WebApplication app)
    {
        var orders = app.MapGroup("/api/orders/{orderNumber}");
        orders.MapGet("", GetOrderAsync);
        orders.MapGet("/invoice", DownloadInvoiceAsync);
    }

    private static async Task<IResult> GetOrderAsync(string orderNumber, HttpRequest request,
        GetOrder query, CancellationToken cancellationToken)
    {
        var validationError = ValidateRequest(orderNumber, request, out var scenario);
        if (validationError is not null)
            return validationError;

        var order = await query.ExecuteAsync(orderNumber, scenario, cancellationToken);
        return order is null
            ? ApiErrors.Problem(404, "order_not_found", "Заявка не найдена", "Проверьте номер заявки.")
            : Results.Ok(order);
    }

    private static async Task<IResult> DownloadInvoiceAsync(string orderNumber, HttpRequest request,
        DownloadInvoice download, CancellationToken cancellationToken)
    {
        var validationError = ValidateRequest(orderNumber, request, out var scenario);
        if (validationError is not null)
            return validationError;

        var document = await download.ExecuteAsync(orderNumber, scenario, cancellationToken);
        return document is null
            ? ApiErrors.Problem(404, "invoice_not_found", "Счёт недоступен",
                "Проверьте номер заявки и наличие счёта на выбранном этапе.")
            : Results.File(document, "application/pdf", "invoice-demo.pdf");
    }

    private static IResult? ValidateRequest(string orderNumber, HttpRequest request, out OrderScenario scenario)
    {
        scenario = OrderScenario.Current;
        if (string.IsNullOrWhiteSpace(orderNumber) || orderNumber.Any(char.IsControl))
            return ApiErrors.Problem(400, "invalid_order_number", "Некорректный номер заявки",
                "Укажите номер заявки без управляющих символов.");

        if (!request.Query.TryGetValue("scenario", out var values))
            return null;

        if (values.Count != 1 || values.ToString().Contains(',') ||
            !Enum.TryParse(values[0], ignoreCase: true, out scenario) || !Enum.IsDefined(scenario))
            return ApiErrors.Problem(400, "invalid_scenario", "Некорректный сценарий",
                "Укажите один сценарий: Current, Received, Ready или Paid.");

        return null;
    }
}
