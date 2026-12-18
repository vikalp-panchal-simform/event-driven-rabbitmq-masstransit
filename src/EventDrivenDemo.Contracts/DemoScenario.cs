using System.Text.Json.Serialization;

namespace EventDrivenDemo.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum DemoScenario
{
    Success = 0,
    PaymentDeclined = 1,
    InsufficientStock = 2
}
