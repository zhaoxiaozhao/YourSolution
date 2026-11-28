using System.Text.Json.Serialization;

namespace YourSolution.Orders.Contracts;

/// <summary>集成事件信封：跨服务投递所需的最小元数据，不依赖任何消息框架。</summary>
public abstract record IntegrationEvent
{
    public Guid MessageId { get; init; } = Guid.NewGuid();

    public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>消息路由键，发布与订阅共用，避免两侧硬编码字符串漂移。</summary>
    [JsonIgnore]
    public abstract string EventType { get; }
}
