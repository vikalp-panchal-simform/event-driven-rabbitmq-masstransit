using System.Text.Json.Serialization;
using EventDrivenDemo.Contracts;

namespace OrderService.Data;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum OrderStatus
{
    Submitted = 0,
    Completed = 1,
    Failed = 2
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PaymentStep
{
    Pending = 0,
    Approved = 1,
    Declined = 2
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StockStep
{
    Pending = 0,
    Reserved = 1,
    Rejected = 2
}

public sealed class Order
{
    public Guid Id { get; set; }
    public string CustomerName { get; set; } = "";
    public string Sku { get; set; } = "";
    public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalAmount { get; set; }
    public OrderStatus Status { get; set; }
    public PaymentStep PaymentStatus { get; set; }
    public StockStep StockStatus { get; set; }
    public DemoScenario Scenario { get; set; }
    public string? FailureReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
