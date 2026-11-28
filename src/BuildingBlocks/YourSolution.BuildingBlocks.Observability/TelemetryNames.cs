namespace YourSolution.BuildingBlocks.Observability;

/// <summary>跨模块共享的 ActivitySource 名称，保证发布端与订阅端使用同一 source。</summary>
public static class TelemetryNames
{
    public const string MessagingActivitySource = "YourSolution.Messaging";
}
