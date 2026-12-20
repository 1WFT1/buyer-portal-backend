using System.Text.Json;
using System.Text.Json.Serialization;
using BuyerPortal.Api;
using BuyerPortal.Application.Invoices;
using BuyerPortal.Application.Orders;
using BuyerPortal.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddPortalStorage(PortalConnection.Read(builder.Configuration),
    Path.Combine(AppContext.BaseDirectory, "Materials"));
builder.Services.AddApiErrors();
builder.Services.AddScoped<GetOrder>();
builder.Services.AddScoped<DownloadInvoice>();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

var app = builder.Build();
await app.Services.InitializePortalStorageAsync(app.Lifetime.ApplicationStopping);
app.UseApiErrors();
if (Directory.Exists(app.Environment.WebRootPath))
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
}

app.MapOrderEndpoints();
app.Run();

public partial class Program;
