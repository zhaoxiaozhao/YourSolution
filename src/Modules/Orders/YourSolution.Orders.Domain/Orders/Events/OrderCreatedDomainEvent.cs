using YourSolution.BuildingBlocks.Domain;

namespace YourSolution.Orders.Domain.Orders.Events;

public sealed record OrderCreatedDomainEvent(
    Guid OrderId,
    string CustomerName,
    decimal TotalAmount,
    string Currency) : IDomainEvent
{
    public DateTimeOffset OccurredOn { get; } = DateTimeOffset.UtcNow;
}
