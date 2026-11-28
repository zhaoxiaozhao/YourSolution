using System.Text.Json.Serialization;

namespace YourSolution.Orders.Contracts;

/// <summary>订单已提交的对外契约。Billing 只依赖此类型，不引用 Orders 内部实现。</summary>
public sealed record OrderSubmittedIntegrationEvent(
    Guid OrderId,
    string CustomerName,
    decimal TotalAmount,
    string Currency,
    DateTimeOffset SubmittedAt) : IntegrationEvent
{
    public const string TypeName = "orders.order-submitted";

    [JsonIgnore]
    public override string EventType => TypeName;
}
