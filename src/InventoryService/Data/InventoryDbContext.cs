using EventDrivenDemo.Contracts;
using Microsoft.EntityFrameworkCore;

namespace InventoryService.Data;

public sealed class InventoryDbContext(DbContextOptions<InventoryDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("products");
            entity.HasKey(product => product.Sku);
            entity.Property(product => product.Sku).HasColumnName("sku").HasMaxLength(64);
            entity.Property(product => product.Name).HasColumnName("name").HasMaxLength(200);
            entity.Property(product => product.OnHand).HasColumnName("on_hand");
        });
    }
}

public static class InventorySeeder
{
    public static async Task SeedAsync(InventoryDbContext db, CancellationToken cancellationToken)
    {
        if (await db.Products.AnyAsync(cancellationToken))
        {
            return;
        }

        db.Products.AddRange(DemoCatalog.Products.Select(product => new Product
        {
            Sku = product.Sku,
            Name = product.Name,
            OnHand = product.InitialStock
        }));

        await db.SaveChangesAsync(cancellationToken);
    }
}
