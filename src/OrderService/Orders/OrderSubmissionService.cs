using EventDrivenDemo.Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using OrderService.Data;

namespace OrderService.Orders;

public sealed class OrderSubmissionService(OrderDbContext db, IPublishEndpoint publishEndpoint)
{
    public async Task<OrderResponse> SubmitAsync(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var product = DemoCatalog.Find(request.Sku)
            ?? throw new UnknownSkuException(request.Sku);

        var now = DateTime.UtcNow;
        var order = new Order
        {
            Id = Guid.CreateVersion7(),
            CustomerName = request.CustomerName.Trim(),
            Sku = product.Sku,
            ProductName = product.Name,
            Quantity = request.Quantity,
            UnitPrice = product.UnitPrice,
            TotalAmount = product.UnitPrice * request.Quantity,
            Status = OrderStatus.Submitted,
            PaymentStatus = PaymentStep.Pending,
            StockStatus = StockStep.Pending,
            Scenario = request.Scenario,
            CreatedAt = now,
            UpdatedAt = now
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);

        await publishEndpoint.Publish(new OrderPlaced
        {
            OrderId = order.Id,
            Sku = order.Sku,
            Quantity = order.Quantity,
            Amount = order.TotalAmount,
            Scenario = order.Scenario
        }, cancellationToken);

        return ToResponse(order);
    }

    public async Task<OrderResponse?> GetAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var order = await db.Orders.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == orderId, cancellationToken);

        return order is null ? null : ToResponse(order);
    }

    public async Task<IReadOnlyList<OrderResponse>> ListAsync(int take, CancellationToken cancellationToken)
    {
        take = Math.Clamp(take, 1, 100);
        var orders = await db.Orders.AsNoTracking()
            .OrderByDescending(order => order.CreatedAt)
            .Take(take)
            .ToListAsync(cancellationToken);

        return orders.Select(ToResponse).ToList();
    }

    public async Task ApplyAsync(Guid orderId, Action<Order> change, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""SELECT "Id" FROM orders WHERE "Id" = {orderId} FOR UPDATE""",
            cancellationToken);

        var order = await db.Orders.FirstOrDefaultAsync(candidate => candidate.Id == orderId, cancellationToken);
        if (order is null)
        {
            return;
        }

        change(order);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public static OrderResponse ToResponse(Order order) =>
        new(
            order.Id,
            order.CustomerName,
            order.Sku,
            order.ProductName,
            order.Quantity,
            order.TotalAmount,
            order.Status.ToString(),
            order.PaymentStatus.ToString(),
            order.StockStatus.ToString(),
            order.Scenario.ToString(),
            order.FailureReason,
            order.CreatedAt);
}

public sealed class UnknownSkuException(string sku) : Exception($"Unknown SKU '{sku}'.")
{
    public string Sku { get; } = sku;
}
