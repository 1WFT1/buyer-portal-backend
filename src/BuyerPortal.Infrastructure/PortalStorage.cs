using BuyerPortal.Application.Invoices;
using BuyerPortal.Application.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BuyerPortal.Infrastructure;

public static class PortalStorage
{
    public static void AddPortalStorage(this IServiceCollection services, string? connectionString, string directory)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            var catalog = new TrainingCatalog(directory);
            services.AddSingleton<IOrderReader>(catalog);
            services.AddSingleton<IInvoiceStore>(catalog);
            return;
        }

        services.AddDbContext<PortalDbContext>(options => options
            .UseNpgsql(connectionString)
            .UseAsyncSeeding((context, _, cancellationToken) =>
                TrainingSeed.LoadAsync((PortalDbContext)context, directory, cancellationToken)));
        services.AddScoped<IOrderReader, PostgresOrderReader>();
        services.AddScoped<IInvoiceStore, PostgresInvoiceStore>();
    }

    public static async Task InitializePortalStorageAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetService<PortalDbContext>();
        if (database is not null)
            await database.Database.MigrateAsync(cancellationToken);
    }
}
