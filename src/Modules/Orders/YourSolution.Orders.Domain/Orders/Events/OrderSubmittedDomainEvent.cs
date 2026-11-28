using YourSolution.BuildingBlocks.Domain;

namespace YourSolution.Orders.Domain.Orders.Events;

public sealed record OrderSubmittedDomainEvent(
    Guid OrderId,
    decimal TotalAmount,
    string Currency) : IDomainEvent
{
    public DateTimeOffset OccurredOn { get; } = DateTimeOffset.UtcNow;
}
