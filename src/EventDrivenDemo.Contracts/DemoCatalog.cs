namespace EventDrivenDemo.Contracts;

public sealed record DemoProduct(string Sku, string Name, decimal UnitPrice, int InitialStock);

/// <summary>
/// Shared product list so the order service prices the same SKUs the inventory service stocks.
/// Each service still owns its own database.
/// </summary>
public static class DemoCatalog
{
    public static IReadOnlyList<DemoProduct> Products { get; } =
    [
        new("WIDGET-1", "Blue Widget", 19.99m, 10_000),
        new("GADGET-2", "Green Gadget", 49.50m, 10_000),
        new("CRATE-3", "Limited Crate", 120.00m, 5)
    ];

    public static DemoProduct? Find(string sku) =>
        Products.FirstOrDefault(product => string.Equals(product.Sku, sku, StringComparison.OrdinalIgnoreCase));
}
