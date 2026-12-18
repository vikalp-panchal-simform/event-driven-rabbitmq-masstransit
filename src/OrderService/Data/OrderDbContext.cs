using Microsoft.EntityFrameworkCore;

namespace OrderService.Data;

public sealed class OrderDbContext(DbContextOptions<OrderDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("orders");
            entity.HasKey(order => order.Id);
            entity.Property(order => order.CustomerName).HasMaxLength(200).IsRequired();
            entity.Property(order => order.Sku).HasMaxLength(64).IsRequired();
            entity.Property(order => order.ProductName).HasMaxLength(200).IsRequired();
            entity.Property(order => order.UnitPrice).HasPrecision(18, 2);
            entity.Property(order => order.TotalAmount).HasPrecision(18, 2);
            entity.Property(order => order.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(order => order.PaymentStatus).HasConversion<string>().HasMaxLength(32);
            entity.Property(order => order.StockStatus).HasConversion<string>().HasMaxLength(32);
            entity.Property(order => order.Scenario).HasConversion<string>().HasMaxLength(32);
            entity.Property(order => order.FailureReason).HasMaxLength(500);
        });
    }
}
