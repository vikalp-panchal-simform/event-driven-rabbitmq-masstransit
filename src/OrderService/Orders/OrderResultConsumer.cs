using EventDrivenDemo.Contracts;
using MassTransit;

namespace OrderService.Orders;

public sealed class OrderResultConsumer(OrderSubmissionService orders, ILogger<OrderResultConsumer> logger) :
    IConsumer<PaymentApproved>,
    IConsumer<PaymentDeclined>,
    IConsumer<StockReserved>,
    IConsumer<StockRejected>
{
    public Task Consume(ConsumeContext<PaymentApproved> context)
    {
        logger.LogInformation("Payment approved for order {OrderId}.", context.Message.OrderId);
        return orders.ApplyAsync(
            context.Message.OrderId,
            order => OrderWorkflow.ApplyPayment(order, approved: true, reason: null),
            context.CancellationToken);
    }

    public Task Consume(ConsumeContext<PaymentDeclined> context)
    {
        logger.LogInformation("Payment declined for order {OrderId}.", context.Message.OrderId);
        return orders.ApplyAsync(
            context.Message.OrderId,
            order => OrderWorkflow.ApplyPayment(order, approved: false, reason: context.Message.Reason),
            context.CancellationToken);
    }

    public Task Consume(ConsumeContext<StockReserved> context)
    {
        logger.LogInformation("Stock reserved for order {OrderId}.", context.Message.OrderId);
        return orders.ApplyAsync(
            context.Message.OrderId,
            order => OrderWorkflow.ApplyStock(order, reserved: true, reason: null),
            context.CancellationToken);
    }

    public Task Consume(ConsumeContext<StockRejected> context)
    {
        logger.LogInformation("Stock rejected for order {OrderId}.", context.Message.OrderId);
        return orders.ApplyAsync(
            context.Message.OrderId,
            order => OrderWorkflow.ApplyStock(order, reserved: false, reason: context.Message.Reason),
            context.CancellationToken);
    }
}

public sealed class OrderResultConsumerDefinition : ConsumerDefinition<OrderResultConsumer>
{
    public OrderResultConsumerDefinition() => EndpointName = QueueNames.OrderService;
}
