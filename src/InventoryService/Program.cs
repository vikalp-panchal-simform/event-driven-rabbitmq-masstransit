using EventDrivenDemo.ServiceDefaults;
using MassTransit;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using InventoryService.Consumers;
using InventoryService.Data;

var builder = WebApplication.CreateBuilder(args);

builder.AddDemoTelemetry("inventory-service");

var connectionString = builder.Configuration.GetConnectionString("Inventory")
    ?? throw new InvalidOperationException("Connection string 'Inventory' is required.");

builder.Services.AddDbContext<InventoryDbContext>(options => options.UseNpgsql(connectionString));

builder.Services.AddMassTransit(bus =>
{
    bus.AddConsumer<InventoryConsumer, InventoryConsumerDefinition>();
    bus.AddDemoMessageRetry();
    bus.UsingDemoRabbitMq(builder.Configuration);
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
    await db.Database.MigrateAsync();
    await InventorySeeder.SeedAsync(db, CancellationToken.None);
}

app.MapGet("/health", async (InventoryDbContext db, CancellationToken cancellationToken) =>
{
    var ready = await db.Database.CanConnectAsync(cancellationToken);
    return ready
        ? Results.Ok(new { status = "Healthy", service = "inventory-service" })
        : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
});

app.MapGet("/api/stock", async (InventoryDbContext db, CancellationToken cancellationToken) =>
    await db.Products.AsNoTracking().OrderBy(product => product.Sku).ToListAsync(cancellationToken));

app.Run();
