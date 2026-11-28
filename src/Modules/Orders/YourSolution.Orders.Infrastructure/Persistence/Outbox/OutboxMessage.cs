namespace YourSolution.Orders.Infrastructure.Persistence.Outbox;

/// <summary>Outbox 记录：与业务聚合同库同事务写入，由后台投递器发送。</summary>
public sealed class OutboxMessage
{
    public Guid Id { get; private set; }

    public string Type { get; private set; } = string.Empty;

    public string Payload { get; private set; } = string.Empty;

    public DateTimeOffset OccurredAt { get; private set; }

    /// <summary>入队时的 W3C traceparent，用于投递时续接原始请求链路。</summary>
    public string? TraceParent { get; private set; }

    public string? TraceState { get; private set; }

    public DateTimeOffset? ProcessedAt { get; private set; }

    public int RetryCount { get; private set; }

    public string? Error { get; private set; }

    private OutboxMessage()
    {
        // EF Core 物化需要
    }

    public static OutboxMessage Create(
        string type,
        string payload,
        DateTimeOffset occurredAt,
        string? traceParent = null,
        string? traceState = null)
        => new()
        {
            Id = Guid.NewGuid(),
            Type = type,
            Payload = payload,
            OccurredAt = occurredAt,
            TraceParent = traceParent,
            TraceState = traceState
        };

    public void MarkProcessed() => ProcessedAt = DateTimeOffset.UtcNow;

    public void MarkFailed(string error)
    {
        RetryCount++;
        Error = error;
    }
}
