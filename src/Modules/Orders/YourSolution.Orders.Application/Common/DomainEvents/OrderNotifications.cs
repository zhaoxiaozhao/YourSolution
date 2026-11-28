using Mediator;

namespace YourSolution.Orders.Application.Common.DomainEvents;

/// <summary>
/// 领域事件的进程内通知契约。领域事件本身不依赖 Mediator，
/// 由应用层显式映射为具体通知类型，保证编译期可校验。
/// </summary>
public sealed record OrderCreatedNotification(
    Guid OrderId,
    string CustomerName,
    decimal TotalAmount,
    string Currency) : INotification;

public sealed record OrderSubmittedNotification(
    Guid OrderId,
    decimal TotalAmount,
    string Currency) : INotification;
