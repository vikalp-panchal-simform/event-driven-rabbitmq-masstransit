using EventDrivenDemo.Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using PaymentService.Data;

namespace PaymentService.Consumers;

public sealed class PaymentConsumer(PaymentDbContext db, ILogger<PaymentConsumer> logger) : IConsumer<OrderPlaced>
{
    public async Task Consume(ConsumeContext<OrderPlaced> context)
    {
        var message = context.Message;
        logger.LogInformation("Order {OrderId} received for payment. Scenario {Scenario}.", message.OrderId, message.Scenario);

        var existing = await db.Payments
            .SingleOrDefaultAsync(payment => payment.OrderId == message.OrderId, context.CancellationToken);

        if (existing is not null)
        {
            await PublishOutcome(context, existing);
            return;
        }

        var declined = message.Scenario == DemoScenario.PaymentDeclined;
        var payment = new Payment
        {
            Id = Guid.CreateVersion7(),
            OrderId = message.OrderId,
            Amount = message.Amount,
            Status = declined ? PaymentStatus.Declined : PaymentStatus.Approved,
            Reason = declined ? "Card declined" : null,
            CreatedAt = DateTime.UtcNow
        };

        db.Payments.Add(payment);
        await db.SaveChangesAsync(context.CancellationToken);
        await PublishOutcome(context, payment);
    }

    private static Task PublishOutcome(ConsumeContext<OrderPlaced> context, Payment payment)
    {
        if (payment.Status == PaymentStatus.Declined)
        {
            return context.Publish(new PaymentDeclined
            {
                OrderId = payment.OrderId,
                Reason = payment.Reason ?? "Card declined"
            });
        }

        return context.Publish(new PaymentApproved { OrderId = payment.OrderId });
    }
}

public sealed class PaymentConsumerDefinition : ConsumerDefinition<PaymentConsumer>
{
    public PaymentConsumerDefinition() => EndpointName = QueueNames.Payment;
}
