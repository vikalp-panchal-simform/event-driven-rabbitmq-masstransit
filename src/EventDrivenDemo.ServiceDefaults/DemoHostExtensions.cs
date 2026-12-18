using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace EventDrivenDemo.ServiceDefaults;

public static class DemoHostExtensions
{
    public static IHostApplicationBuilder AddDemoTelemetry(this IHostApplicationBuilder builder, string serviceName)
    {
        var endpoint = builder.Configuration["OpenTelemetry:OtlpEndpoint"];

        builder.Services
            .AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(serviceName))
            .WithTracing(tracing =>
            {
                tracing
                    .AddSource("MassTransit")
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddNpgsql();

                if (!string.IsNullOrWhiteSpace(endpoint))
                {
                    tracing.AddOtlpExporter(options => options.Endpoint = new Uri(endpoint));
                }
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddMeter("MassTransit")
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddNpgsqlInstrumentation();

                if (!string.IsNullOrWhiteSpace(endpoint))
                {
                    metrics.AddOtlpExporter(options => options.Endpoint = new Uri(endpoint));
                }
            });

        return builder;
    }

    public static void AddDemoMessageRetry(this IBusRegistrationConfigurator configurator)
    {
        configurator.AddConfigureEndpointsCallback((_, _, endpoint) =>
        {
            // A thrown exception is retried, then the message is copied to the queue's _error queue.
            endpoint.UseMessageRetry(retry => retry.Intervals(
                TimeSpan.FromSeconds(1),
                TimeSpan.FromSeconds(3),
                TimeSpan.FromSeconds(5)));
        });
    }

    public static void UsingDemoRabbitMq(this IBusRegistrationConfigurator configurator, IConfiguration configuration)
    {
        configurator.SetKebabCaseEndpointNameFormatter();

        configurator.UsingRabbitMq((context, bus) =>
        {
            var options = configuration.GetSection(RabbitMqOptions.SectionName).Get<RabbitMqOptions>()
                ?? new RabbitMqOptions();

            bus.Host(options.Host, options.Port, options.VirtualHost, host =>
            {
                host.Username(options.Username);
                host.Password(options.Password);
            });

            bus.ConfigureEndpoints(context);
        });
    }
}
