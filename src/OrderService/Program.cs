using System.Text.Json.Serialization;
using EventDrivenDemo.ServiceDefaults;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using OrderService.Data;
using OrderService.Orders;
using OrderService.Swagger;

var builder = WebApplication.CreateBuilder(args);

builder.AddDemoTelemetry("order-service");

var connectionString = builder.Configuration.GetConnectionString("Orders")
    ?? throw new InvalidOperationException("Connection string 'Orders' is required.");

builder.Services.AddDbContext<OrderDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<OrderSubmissionService>();

builder.Services.AddMassTransit(bus =>
{
    bus.AddConsumer<OrderResultConsumer, OrderResultConsumerDefinition>();
    bus.AddDemoMessageRetry();
    bus.UsingDemoRabbitMq(builder.Configuration);
});

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddOrderSwagger();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    await db.Database.MigrateAsync();
}

app.UseExceptionHandler();
app.UseOrderSwagger();
app.MapGet("/", () => Results.Redirect("/swagger"));
app.MapGet("/health", async (OrderDbContext db, CancellationToken cancellationToken) =>
{
    var ready = await db.Database.CanConnectAsync(cancellationToken);
    return ready
        ? Results.Ok(new { status = "Healthy", service = "order-service" })
        : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
});
app.MapControllers();
app.Run();
