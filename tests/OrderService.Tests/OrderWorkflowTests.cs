using OrderService.Data;
using OrderService.Orders;
using Xunit;

namespace OrderService.Tests;

public class OrderWorkflowTests
{
    [Fact]
    public void Stays_submitted_until_both_results_arrive()
    {
        var order = NewOrder();

        OrderWorkflow.ApplyPayment(order, approved: true, reason: null);

        Assert.Equal(OrderStatus.Submitted, order.Status);
        Assert.Equal(PaymentStep.Approved, order.PaymentStatus);
        Assert.Equal(StockStep.Pending, order.StockStatus);
    }

    [Fact]
    public void Completes_when_payment_and_stock_succeed()
    {
        var order = NewOrder();

        OrderWorkflow.ApplyPayment(order, approved: true, reason: null);
        OrderWorkflow.ApplyStock(order, reserved: true, reason: null);

        Assert.Equal(OrderStatus.Completed, order.Status);
        Assert.Null(order.FailureReason);
    }

    [Fact]
    public void Fails_when_payment_is_declined()
    {
        var order = NewOrder();

        OrderWorkflow.ApplyStock(order, reserved: true, reason: null);
        OrderWorkflow.ApplyPayment(order, approved: false, reason: "Card declined");

        Assert.Equal(OrderStatus.Failed, order.Status);
        Assert.Equal(PaymentStep.Declined, order.PaymentStatus);
        Assert.Equal(StockStep.Reserved, order.StockStatus);
        Assert.Equal("Card declined", order.FailureReason);
    }

    [Fact]
    public void Fails_when_stock_is_rejected()
    {
        var order = NewOrder();

        OrderWorkflow.ApplyPayment(order, approved: true, reason: null);
        OrderWorkflow.ApplyStock(order, reserved: false, reason: "Insufficient stock");

        Assert.Equal(OrderStatus.Failed, order.Status);
        Assert.Equal("Insufficient stock", order.FailureReason);
    }

    [Fact]
    public void Ignores_a_duplicate_result()
    {
        var order = NewOrder();

        OrderWorkflow.ApplyPayment(order, approved: true, reason: null);
        OrderWorkflow.ApplyPayment(order, approved: false, reason: "Card declined");

        Assert.Equal(PaymentStep.Approved, order.PaymentStatus);
        Assert.Equal(OrderStatus.Submitted, order.Status);
    }

    private static Order NewOrder() => new()
    {
        Id = Guid.CreateVersion7(),
        Status = OrderStatus.Submitted,
        PaymentStatus = PaymentStep.Pending,
        StockStatus = StockStep.Pending
    };
}
