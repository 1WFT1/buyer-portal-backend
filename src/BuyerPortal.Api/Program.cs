using System.Text.Json;
using System.Text.Json.Serialization;
using BuyerPortal.Application.Invoices;
using BuyerPortal.Application.Orders;
using BuyerPortal.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddPortalStorage(builder.Configuration.GetConnectionString("Portal"),
    Path.Combine(AppContext.BaseDirectory, "Materials"));
builder.Services.AddScoped<GetOrder>();
builder.Services.AddScoped<DownloadInvoice>();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

var app = builder.Build();
await app.Services.InitializePortalStorageAsync(app.Lifetime.ApplicationStopping);
var orders = app.MapGroup("/api/orders/{orderNumber}");
orders.MapGet("", async (string orderNumber, OrderScenario? scenario, GetOrder query, CancellationToken cancellationToken) =>
{
    var selectedScenario = scenario ?? OrderScenario.Current;
    if (!Enum.IsDefined(selectedScenario))
        return Results.BadRequest();

    var order = await query.ExecuteAsync(orderNumber, selectedScenario, cancellationToken);
    return order is null ? Results.NotFound() : Results.Ok(order);
});

orders.MapGet("/invoice", async (string orderNumber, OrderScenario? scenario, DownloadInvoice download,
    CancellationToken cancellationToken) =>
{
    var selectedScenario = scenario ?? OrderScenario.Current;
    if (!Enum.IsDefined(selectedScenario))
        return Results.BadRequest();

    var document = await download.ExecuteAsync(orderNumber, selectedScenario, cancellationToken);
    return document is null ? Results.NotFound() : Results.File(document, "application/pdf", "invoice-demo.pdf");
});

app.Run();
