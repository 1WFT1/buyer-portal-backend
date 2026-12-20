using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BuyerPortal.Infrastructure;

internal sealed class PortalDesignFactory : IDesignTimeDbContextFactory<PortalDbContext>
{
    public PortalDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Portal");
        var options = new DbContextOptionsBuilder<PortalDbContext>().UseNpgsql(connectionString);
        return new PortalDbContext(options.Options);
    }
}
