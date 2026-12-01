using YourSolution.BuildingBlocks.Domain;

namespace YourSolution.FoodOrdering.Application.Abstractions;

/// <summary>领域事件分发器：在事务提交后把领域事件转为进程内通知。</summary>
public interface IDomainEventDispatcher
{
    Task DispatchAsync(IReadOnlyCollection<IDomainEvent> domainEvents, CancellationToken cancellationToken = default);
}
