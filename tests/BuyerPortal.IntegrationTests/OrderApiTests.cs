using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BuyerPortal.Application.Orders;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace BuyerPortal.IntegrationTests;

public sealed class OrderApiTests(PortalFixture portal) : IClassFixture<PortalFixture>
{
    private const string OrderPath = "/api/orders/853933";

    [Fact]
    public async Task ReturnsTrainingOrderWithNinePricesAndOnePendingItem()
    {
        var order = await portal.Client.GetFromJsonAsync<JsonElement>(OrderPath);
        Assert.Equal("853933", order.GetProperty("number").GetString());
        Assert.Equal("buyer@example.com", order.GetProperty("payer").GetProperty("email").GetString());
        Assert.Equal("matching", order.GetProperty("status").GetString());
        Assert.True(order.GetProperty("isPreliminary").GetBoolean());
        Assert.Equal(131786m, order.GetProperty("totalAmount").GetDecimal());
        Assert.Equal(9, order.GetProperty("matchedCount").GetInt32());
        var items = order.GetProperty("items");
        Assert.Equal(10, items.GetArrayLength());
        Assert.Equal("DEMO-001", items[0].GetProperty("supplierSku").GetString());
        Assert.Equal(16304m, items[0].GetProperty("lineTotal").GetDecimal());
        Assert.Equal("pending", items[9].GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, items[9].GetProperty("unitPrice").ValueKind);
        Assert.Equal(JsonValueKind.Null, items[9].GetProperty("lineTotal").ValueKind);
    }

    [Fact]
    public async Task SecondStartupKeepsExistingRowsAndReadsTheDatabase()
    {
        await using var connection = new NpgsqlConnection(portal.ConnectionString);
        await connection.OpenAsync();
        await using var update = new NpgsqlCommand(
            "UPDATE buyers SET name = 'Test buyer' WHERE email = 'buyer@example.com'", connection);
        Assert.Equal(1, await update.ExecuteNonQueryAsync());
        try
        {
            await using var secondHost = portal.CreateFactory();
            using var client = secondHost.CreateClient();
            var order = await client.GetFromJsonAsync<JsonElement>(OrderPath);
            Assert.Equal("Test buyer", order.GetProperty("payer").GetProperty("name").GetString());
            await using var counts = new NpgsqlCommand("""
                SELECT (SELECT count(*) FROM buyers), (SELECT count(*) FROM orders),
                       (SELECT count(*) FROM order_items), (SELECT count(*) FROM supplier_offers),
                       (SELECT count(*) FROM invoices)
                """, connection);
            await using var reader = await counts.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            Assert.Equal(new long[] { 1, 1, 10, 9, 1 }, Enumerable.Range(0, 5).Select(reader.GetInt64));
        }
        finally
        {
            await using var restore = new NpgsqlCommand(
                "UPDATE buyers SET name = 'ООО Учебный покупатель' WHERE email = 'buyer@example.com'", connection);
            await restore.ExecuteNonQueryAsync();
        }
    }

    [Fact]
    public async Task PreviewingPaymentLeavesStoredOrderUnchanged()
    {
        var paid = await portal.Client.GetFromJsonAsync<JsonElement>(OrderPath + "?scenario=Paid");
        Assert.Equal("paid", paid.GetProperty("invoice").GetProperty("paymentStatus").GetString());
        var ready = await portal.Client.GetFromJsonAsync<JsonElement>(OrderPath + "?scenario=Ready");
        Assert.Equal("ready", ready.GetProperty("status").GetString());
        Assert.Equal("unavailable", ready.GetProperty("items")[9].GetProperty("status").GetString());
        var received = await portal.Client.GetFromJsonAsync<JsonElement>(OrderPath + "?scenario=Received");
        Assert.Equal(JsonValueKind.Null, received.GetProperty("invoice").ValueKind);
        var current = await portal.Client.GetFromJsonAsync<JsonElement>(OrderPath + "?scenario=Current");
        Assert.Equal("unpaid", current.GetProperty("invoice").GetProperty("paymentStatus").GetString());
        Assert.Equal("pending", current.GetProperty("items")[9].GetProperty("status").GetString());
    }

    [Fact]
    public async Task ReturnsOriginalPdfAsAttachment()
    {
        using var response = await portal.Client.GetAsync(OrderPath + "/invoice");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("attachment", response.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal("invoice-demo.pdf", response.Content.Headers.ContentDisposition?.FileNameStar);
        var original = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "Materials", "invoice-demo.pdf"));
        Assert.Equal(original, await response.Content.ReadAsByteArrayAsync());
    }

    [Theory]
    [InlineData(OrderPath + "?scenario=bogus", 400, "invalid_scenario")]
    [InlineData(OrderPath + "?scenario=Paid&scenario=Current", 400, "invalid_scenario")]
    [InlineData(OrderPath + "/invoice?scenario=99", 400, "invalid_scenario")]
    [InlineData(OrderPath + "/invoice?scenario=Received,Paid", 400, "invalid_scenario")]
    [InlineData("/api/orders/%20", 400, "invalid_order_number")]
    [InlineData("/api/orders/missing", 404, "order_not_found")]
    [InlineData(OrderPath + "/invoice?scenario=Received", 404, "invoice_not_found")]
    [InlineData("/api/orders/missing/invoice", 404, "invoice_not_found")]
    [InlineData("/api/unknown", 404, "route_not_found")]
    public async Task ReportsInvalidRequests(string path, int status, string code)
    {
        using var response = await portal.Client.GetAsync(path);
        await AssertProblemAsync(response, status, code);
    }

    [Fact]
    public async Task UnsupportedMethodPreservesAllowHeader()
    {
        using var response = await portal.Client.PostAsync(OrderPath, null);
        await AssertProblemAsync(response, 405, "method_not_allowed");
        Assert.Contains("GET", response.Content.Headers.Allow);
    }

    [Theory]
    [InlineData(false, 500, "internal_error")]
    [InlineData(true, 503, "service_unavailable")]
    public async Task HidesInternalFailureDetails(bool timeout, int status, string code)
    {
        await using var host = portal.Factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.AddSingleton<IOrderReader>(new FailingReader(timeout))));
        using var client = host.CreateClient();
        using var response = await client.GetAsync(OrderPath);
        await AssertProblemAsync(response, status, code);
        Assert.DoesNotContain("private diagnostic", await response.Content.ReadAsStringAsync());
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, int status, string code)
    {
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(status, problem.GetProperty("status").GetInt32());
        Assert.Equal(code, problem.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("traceId").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("detail").GetString()));
    }

    private sealed class FailingReader(bool timeout) : IOrderReader
    {
        public Task<OrderSnapshot?> FindAsync(string orderNumber, CancellationToken cancellationToken)
        {
            if (timeout)
                throw new TimeoutException("private diagnostic");

            throw new InvalidOperationException("private diagnostic");
        }
    }
}
