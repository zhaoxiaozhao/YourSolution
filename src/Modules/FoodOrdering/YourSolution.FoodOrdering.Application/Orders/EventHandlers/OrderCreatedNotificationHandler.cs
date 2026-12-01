using Mediator;
using Microsoft.Extensions.Logging;
using YourSolution.FoodOrdering.Application.Common.DomainEvents;

namespace YourSolution.FoodOrdering.Application.Orders.EventHandlers;

/// <summary>订单创建后的进程内通知处理：本期仅记录结构化日志。</summary>
public sealed class OrderCreatedNotificationHandler(ILogger<OrderCreatedNotificationHandler> logger)
    : INotificationHandler<OrderCreatedNotification>
{
    public ValueTask Handle(OrderCreatedNotification notification, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "订单 {OrderNo} 已创建：用户 {UserId}，商家 {MerchantId}，金额 {TotalAmount} {Currency}。",
            notification.OrderNo,
            notification.UserId,
            notification.MerchantId,
            notification.TotalAmount,
            notification.Currency);

        return ValueTask.CompletedTask;
    }
}
