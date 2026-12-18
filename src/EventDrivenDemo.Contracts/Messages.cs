namespace EventDrivenDemo.Contracts;

public interface IOrderMessage
{
    Guid OrderId { get; }
}

public class OrderPlaced : IOrderMessage
{
    public Guid OrderId { get; set; }
    public string Sku { get; set; } = "";
    public int Quantity { get; set; }
    public decimal Amount { get; set; }
    public DemoScenario Scenario { get; set; }
}

public class PaymentApproved : IOrderMessage
{
    public Guid OrderId { get; set; }
}

public class PaymentDeclined : IOrderMessage
{
    public Guid OrderId { get; set; }
    public string Reason { get; set; } = "";
}

public class StockReserved : IOrderMessage
{
    public Guid OrderId { get; set; }
}

public class StockRejected : IOrderMessage
{
    public Guid OrderId { get; set; }
    public string Reason { get; set; } = "";
}
