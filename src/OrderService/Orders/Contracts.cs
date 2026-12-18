using System.ComponentModel.DataAnnotations;
using EventDrivenDemo.Contracts;

namespace OrderService.Orders;

public sealed class CreateOrderRequest
{
    [Required]
    [MaxLength(200)]
    public string CustomerName { get; set; } = "";

    [Required]
    [MaxLength(64)]
    public string Sku { get; set; } = "";

    [Range(1, 1000)]
    public int Quantity { get; set; }

    public DemoScenario Scenario { get; set; } = DemoScenario.Success;
}

public sealed record OrderResponse(
    Guid OrderId,
    string CustomerName,
    string Sku,
    string ProductName,
    int Quantity,
    decimal TotalAmount,
    string Status,
    string PaymentStatus,
    string StockStatus,
    string Scenario,
    string? FailureReason,
    DateTime CreatedAt);

public sealed record CatalogItemResponse(string Sku, string Name, decimal UnitPrice, int InitialStock);
