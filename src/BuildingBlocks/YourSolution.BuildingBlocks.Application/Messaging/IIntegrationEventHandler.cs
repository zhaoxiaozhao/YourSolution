namespace YourSolution.BuildingBlocks.Application.Messaging;

/// <summary>
/// 跨服务集成事件处理器契约。与 Mediator 解耦，消费端可按事件类型直接解析实现。
/// </summary>
public interface IIntegrationEventHandler<in TIntegrationEvent>
    where TIntegrationEvent : class
{
    Task HandleAsync(TIntegrationEvent integrationEvent, CancellationToken cancellationToken = default);
}
