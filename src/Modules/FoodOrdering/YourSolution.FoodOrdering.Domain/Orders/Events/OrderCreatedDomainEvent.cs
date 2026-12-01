using YourSolution.BuildingBlocks.Domain;

namespace YourSolution.FoodOrdering.Domain.Orders.Events;

public sealed record OrderCreatedDomainEvent(
    Guid OrderId,
    string OrderNo,
    Guid UserId,
    Guid MerchantId,
    decimal TotalAmount,
    string Currency) : IDomainEvent
{
    public DateTimeOffset OccurredOn { get; } = DateTimeOffset.UtcNow;
}
