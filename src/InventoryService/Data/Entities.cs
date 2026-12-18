namespace InventoryService.Data;

public sealed class Product
{
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public int OnHand { get; set; }
}
