using YourSolution.BuildingBlocks.Domain;
using YourSolution.FoodOrdering.Application.Abstractions;
using YourSolution.FoodOrdering.Application.Orders.Dtos;
using YourSolution.FoodOrdering.Domain.Orders;

namespace YourSolution.FoodOrdering.Application.UnitTests.Fakes;

internal sealed class FakeOrderRepository : IOrderRepository
{
    public Dictionary<Guid, Order> Orders { get; } = [];

    public HashSet<string> ExistingOrderNos { get; } = [];

    public int AddCount { get; private set; }

    public Task<Order?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default)
        => Task.FromResult(Orders.GetValueOrDefault(orderId));

    public Task<bool> ExistsByOrderNoAsync(string orderNo, CancellationToken cancellationToken = default)
        => Task.FromResult(ExistingOrderNos.Contains(orderNo));

    public Task AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        AddCount++;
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

internal sealed class FakeOrderNoGenerator(params string[] candidates) : IOrderNoGenerator
{
    private readonly Queue<string> _candidates = new(candidates);

    public int CallCount { get; private set; }

    public string Next()
    {
        CallCount++;
        return _candidates.Count > 0
            ? _candidates.Dequeue()
            : $"{DateTimeOffset.UtcNow:yyyyMMddHHmmss}{CallCount:D6}";
    }
}

internal sealed class FakeDomainEventDispatcher : IDomainEventDispatcher
{
    public IReadOnlyCollection<IDomainEvent>? Dispatched { get; private set; }

    public Task DispatchAsync(
        IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken = default)
    {
        Dispatched = domainEvents.ToArray();
        return Task.CompletedTask;
    }
}

internal sealed class FakeOrderReadRepository : IOrderReadRepository
{
    public OrderDto? Order { get; set; }

    public Task<OrderDto?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default)
        => Task.FromResult(Order?.Id == orderId ? Order : null);
}

internal sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => utcNow;
}
