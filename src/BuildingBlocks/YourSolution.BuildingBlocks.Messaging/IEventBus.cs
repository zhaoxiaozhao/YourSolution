namespace YourSolution.BuildingBlocks.Messaging;

/// <summary>跨服务事件总线的发布端抽象，便于测试替换与更换中间件。</summary>
public interface IEventBus
{
    Task PublishAsync(string eventType, string payload, CancellationToken cancellationToken = default);
}
