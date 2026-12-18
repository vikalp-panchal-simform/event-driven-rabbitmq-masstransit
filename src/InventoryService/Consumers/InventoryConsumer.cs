using EventDrivenDemo.Contracts;
using InventoryService.Data;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace InventoryService.Consumers;

public sealed class InventoryConsumer(InventoryDbContext db, ILogger<InventoryConsumer> logger) : IConsumer<OrderPlaced>
{
    public async Task Consume(ConsumeContext<OrderPlaced> context)
    {
        var message = context.Message;
        logger.LogInformation("Order {OrderId} received for stock. Sku {Sku}, quantity {Quantity}.", message.OrderId, message.Sku, message.Quantity);

        await using var transaction = await db.Database.BeginTransactionAsync(context.CancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT sku FROM products WHERE sku = {message.Sku} FOR UPDATE",
            context.CancellationToken);

        var product = await db.Products.FirstOrDefaultAsync(item => item.Sku == message.Sku, context.CancellationToken);
        if (product is null)
        {
            await context.Publish(new StockRejected
            {
                OrderId = message.OrderId,
                Reason = $"Unknown SKU {message.Sku}"
            });
            return;
        }

        var simulatedShortage = message.Scenario == DemoScenario.InsufficientStock;
        if (simulatedShortage || product.OnHand < message.Quantity)
        {
            var reason = simulatedShortage
                ? "Insufficient stock"
                : $"{product.Sku} has {product.OnHand} on hand, requested {message.Quantity}";
            logger.LogInformation("Stock rejected for order {OrderId}. {Reason}", message.OrderId, reason);
            await context.Publish(new StockRejected
            {
                OrderId = message.OrderId,
                Reason = reason
            });
            return;
        }

        product.OnHand -= message.Quantity;
        await db.SaveChangesAsync(context.CancellationToken);
        await transaction.CommitAsync(context.CancellationToken);

        logger.LogInformation("Reserved {Quantity} of {Sku} for order {OrderId}. {OnHand} left.", message.Quantity, product.Sku, message.OrderId, product.OnHand);
        await context.Publish(new StockReserved { OrderId = message.OrderId });
    }
}

public sealed class InventoryConsumerDefinition : ConsumerDefinition<InventoryConsumer>
{
    public InventoryConsumerDefinition() => EndpointName = QueueNames.Inventory;
}
