using Mediator;
using Microsoft.Extensions.Logging;
using YourSolution.Orders.Application.Common.DomainEvents;

namespace YourSolution.Orders.Application.Orders.EventHandlers;

/// <summary>订单提交后的进程内反应。</summary>
public sealed class OrderSubmittedNotificationHandler(ILogger<OrderSubmittedNotificationHandler> logger)
    : INotificationHandler<OrderSubmittedNotification>
{
    public ValueTask Handle(OrderSubmittedNotification notification, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "订单已提交：OrderId={OrderId} Total={TotalAmount} {Currency}",
            notification.OrderId,
            notification.TotalAmount,
            notification.Currency);

        return default;
    }
}
