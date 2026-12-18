using System.Text.Json.Serialization;
using EventDrivenDemo.ServiceDefaults;
using MassTransit;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PaymentService.Consumers;
using PaymentService.Data;

var builder = WebApplication.CreateBuilder(args);

builder.AddDemoTelemetry("payment-service");

var connectionString = builder.Configuration.GetConnectionString("Payments")
    ?? throw new InvalidOperationException("Connection string 'Payments' is required.");

builder.Services.AddDbContext<PaymentDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddMassTransit(bus =>
{
    bus.AddConsumer<PaymentConsumer, PaymentConsumerDefinition>();
    bus.AddDemoMessageRetry();
    bus.UsingDemoRabbitMq(builder.Configuration);
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
    await db.Database.MigrateAsync();
}

app.MapGet("/health", async (PaymentDbContext db, CancellationToken cancellationToken) =>
{
    var ready = await db.Database.CanConnectAsync(cancellationToken);
    return ready
        ? Results.Ok(new { status = "Healthy", service = "payment-service" })
        : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
});

app.MapGet("/api/payments", async (PaymentDbContext db, CancellationToken cancellationToken) =>
    await db.Payments.AsNoTracking().OrderByDescending(payment => payment.CreatedAt).Take(50).ToListAsync(cancellationToken));

app.Run();
