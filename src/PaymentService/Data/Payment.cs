using System.Text.Json.Serialization;

namespace PaymentService.Data;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PaymentStatus
{
    Approved = 0,
    Declined = 1
}

public sealed class Payment
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public decimal Amount { get; set; }
    public PaymentStatus Status { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; }
}
