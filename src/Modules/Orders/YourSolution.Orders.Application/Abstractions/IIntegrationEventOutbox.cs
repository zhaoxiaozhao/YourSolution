using YourSolution.Orders.Contracts;

namespace YourSolution.Orders.Application.Abstractions;

/// <summary>
/// 集成事件出口。实现必须复用当前请求的 DbContext，
/// 保证业务变更与 Outbox 记录在同一事务内提交。
/// </summary>
public interface IIntegrationEventOutbox
{
    void Enqueue<TIntegrationEvent>(TIntegrationEvent integrationEvent)
        where TIntegrationEvent : IntegrationEvent;
}
