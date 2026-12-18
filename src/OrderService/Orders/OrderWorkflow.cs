using OrderService.Data;

namespace OrderService.Orders;

public static class OrderWorkflow
{
    public static void ApplyPayment(Order order, bool approved, string? reason)
    {
        if (order.PaymentStatus != PaymentStep.Pending)
        {
            return;
        }

        order.PaymentStatus = approved ? PaymentStep.Approved : PaymentStep.Declined;
        order.UpdatedAt = DateTime.UtcNow;
        if (!approved)
        {
            AddReason(order, reason ?? "Payment declined");
        }

        Settle(order);
    }

    public static void ApplyStock(Order order, bool reserved, string? reason)
    {
        if (order.StockStatus != StockStep.Pending)
        {
            return;
        }

        order.StockStatus = reserved ? StockStep.Reserved : StockStep.Rejected;
        order.UpdatedAt = DateTime.UtcNow;
        if (!reserved)
        {
            AddReason(order, reason ?? "Insufficient stock");
        }

        Settle(order);
    }

    private static void Settle(Order order)
    {
        if (order.PaymentStatus == PaymentStep.Pending || order.StockStatus == StockStep.Pending)
        {
            return;
        }

        var paid = order.PaymentStatus == PaymentStep.Approved;
        var stocked = order.StockStatus == StockStep.Reserved;
        order.Status = paid && stocked ? OrderStatus.Completed : OrderStatus.Failed;
    }

    private static void AddReason(Order order, string reason)
    {
        order.FailureReason = string.IsNullOrWhiteSpace(order.FailureReason)
            ? reason
            : $"{order.FailureReason}; {reason}";
    }
}
