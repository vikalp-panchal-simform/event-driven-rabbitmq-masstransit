using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using OrderService.Orders;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace OrderService.Swagger;

public static class OrderSwaggerExtensions
{
    public static IServiceCollection AddOrderSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Order API",
                Version = "v1",
                Description = "Place an order with POST /api/orders. Payment and inventory finish through RabbitMQ. Poll GET /api/orders/{id} until status is Completed or Failed."
            });
            options.SchemaFilter<CreateOrderExampleSchemaFilter>();
        });

        return services;
    }

    public static WebApplication UseOrderSwagger(this WebApplication app)
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "Order API");
            options.DocumentTitle = "Order API";
        });

        return app;
    }
}

internal sealed class CreateOrderExampleSchemaFilter : ISchemaFilter
{
    private const string PlaceOrderExample = """
        {
          "customerName": "Ada Lovelace",
          "sku": "WIDGET-1",
          "quantity": 1,
          "scenario": "Success"
        }
        """;

    public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
    {
        if (context.Type != typeof(CreateOrderRequest) || schema is not OpenApiSchema concrete)
        {
            return;
        }

        concrete.Examples = [JsonNode.Parse(PlaceOrderExample)!];
    }
}
