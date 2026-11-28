using YourSolution.Orders.Application.Abstractions;
using YourSolution.Orders.Contracts;
using YourSolution.Orders.Domain.Orders;
using YourSolution.BuildingBlocks.Domain;

namespace YourSolution.Orders.Application.UnitTests.Fakes;

internal sealed class FakeOrderRepository : IOrderRepository
{
    public Dictionary<Guid, Order> Orders { get; } = [];

    public Task<Order?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default)
        => Task.FromResult(Orders.GetValueOrDefault(orderId));

    public Task AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        Orders[order.Id] = order;
        return Task.CompletedTask;
    }
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;
        return Task.FromResult(1);
    }
}

internal sealed class FakeDomainEventDispatcher : IDomainEventDispatcher
{
    public List<IDomainEvent> DispatchedEvents { get; } = [];

    public Task DispatchAsync(
        IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken = default)
    {
        DispatchedEvents.AddRange(domainEvents);
        return Task.CompletedTask;
    }
}

internal sealed class FakeIntegrationEventOutbox : IIntegrationEventOutbox
{
    public List<IntegrationEvent> EnqueuedEvents { get; } = [];

    public void Enqueue<TIntegrationEvent>(TIntegrationEvent integrationEvent)
        where TIntegrationEvent : IntegrationEvent
        => EnqueuedEvents.Add(integrationEvent);
}
