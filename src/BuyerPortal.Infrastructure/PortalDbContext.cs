using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace BuyerPortal.Infrastructure;

internal sealed class PortalDbContext(DbContextOptions<PortalDbContext> options) : DbContext(options)
{
    public DbSet<OrderRecord> Orders => Set<OrderRecord>();
    public DbSet<InvoiceRecord> Invoices => Set<InvoiceRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BuyerRecord>().ToTable("buyers");

        var orders = modelBuilder.Entity<OrderRecord>();
        orders.ToTable("orders");
        orders.HasKey(order => order.Number);
        orders.Property(order => order.Status).HasConversion<string>();
        orders.HasOne(order => order.Buyer).WithMany().HasForeignKey("buyer_id")
            .IsRequired().OnDelete(DeleteBehavior.Restrict);
        orders.HasMany(order => order.Items).WithOne().HasForeignKey(item => item.OrderNumber);
        orders.HasOne(order => order.Invoice).WithOne()
            .HasForeignKey<InvoiceRecord>(invoice => invoice.OrderNumber);

        var items = modelBuilder.Entity<OrderItemRecord>();
        items.ToTable("order_items", table => table.HasCheckConstraint("positive_quantity", "quantity > 0"));
        items.HasKey(item => new { item.OrderNumber, item.LineNumber });
        items.HasOne(item => item.Offer).WithOne()
            .HasForeignKey<SupplierOfferRecord>(offer => new { offer.OrderNumber, offer.LineNumber });

        var offers = modelBuilder.Entity<SupplierOfferRecord>();
        offers.ToTable("supplier_offers", table => table.HasCheckConstraint("valid_price", "unit_price >= 0"));
        offers.HasKey(offer => new { offer.OrderNumber, offer.LineNumber });
        offers.Property(offer => offer.UnitPrice).HasPrecision(18, 2);

        var invoices = modelBuilder.Entity<InvoiceRecord>();
        invoices.ToTable("invoices", table =>
        {
            table.HasCheckConstraint("valid_payment", "amount > 0 AND paid_amount BETWEEN 0 AND amount");
            table.HasCheckConstraint("nonempty_document", "octet_length(document) > 0");
        });
        invoices.HasKey(invoice => invoice.Number);
        invoices.Property(invoice => invoice.Amount).HasPrecision(18, 2);
        invoices.Property(invoice => invoice.PaidAmount).HasPrecision(18, 2);

        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entity.GetProperties())
                property.SetColumnName(JsonNamingPolicy.SnakeCaseLower.ConvertName(property.Name));
        }
    }
}
