using Mediator;
using YourSolution.Orders.Application.Abstractions;
using YourSolution.BuildingBlocks.Domain;
using YourSolution.Orders.Domain.Orders.Events;

namespace YourSolution.Orders.Application.Common.DomainEvents;

/// <summary>
/// 进程内领域事件分发：显式把领域事件映射为应用层通知。
/// 跨模块协作走集成事件与 Outbox，不在此处实现。
/// </summary>
public sealed class DomainEventDispatcher(IPublisher publisher) : IDomainEventDispatcher
{
    public async Task DispatchAsync(
        IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken = default)
    {
        foreach (var domainEvent in domainEvents)
        {
            switch (domainEvent)
            {
                case OrderCreatedDomainEvent created:
                    await publisher.Publish(
                        new OrderCreatedNotification(created.OrderId, created.CustomerName, created.TotalAmount, created.Currency),
                        cancellationToken);
                    break;

                case OrderSubmittedDomainEvent submitted:
                    await publisher.Publish(
                        new OrderSubmittedNotification(submitted.OrderId, submitted.TotalAmount, submitted.Currency),
                        cancellationToken);
                    break;
            }
        }
    }
}
