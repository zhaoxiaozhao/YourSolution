using Mediator;
using Microsoft.Extensions.Logging;
using YourSolution.Orders.Application.Common.DomainEvents;

namespace YourSolution.Orders.Application.Orders.EventHandlers;

/// <summary>订单创建后的进程内反应，演示“领域事件 → 应用层处理器”链路。</summary>
public sealed class OrderCreatedNotificationHandler(ILogger<OrderCreatedNotificationHandler> logger)
    : INotificationHandler<OrderCreatedNotification>
{
    public ValueTask Handle(OrderCreatedNotification notification, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "订单已创建：OrderId={OrderId} Customer={CustomerName} Total={TotalAmount} {Currency}",
            notification.OrderId,
            notification.CustomerName,
            notification.TotalAmount,
            notification.Currency);

        return default;
    }
}
