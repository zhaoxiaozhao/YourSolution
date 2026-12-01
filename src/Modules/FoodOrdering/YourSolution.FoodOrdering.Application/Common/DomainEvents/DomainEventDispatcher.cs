using Mediator;
using YourSolution.BuildingBlocks.Domain;
using YourSolution.FoodOrdering.Application.Abstractions;
using YourSolution.FoodOrdering.Domain.Orders.Events;

namespace YourSolution.FoodOrdering.Application.Common.DomainEvents;

/// <summary>
/// 进程内领域事件分发：显式把领域事件映射为应用层通知。
/// 跨服务协作后续走集成事件与 Outbox，本期不涉及。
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
                        new OrderCreatedNotification(
                            created.OrderId,
                            created.OrderNo,
                            created.UserId,
                            created.MerchantId,
                            created.TotalAmount,
                            created.Currency),
                        cancellationToken);
                    break;
            }
        }
    }
}
