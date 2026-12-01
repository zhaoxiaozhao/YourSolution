using Mediator;
using Microsoft.Extensions.Logging;
using YourSolution.FoodOrdering.Application.Abstractions;
using YourSolution.FoodOrdering.Application.Orders.Dtos;

namespace YourSolution.FoodOrdering.Application.Orders.Queries.GetOrder;

/// <summary>
/// 查询订单：只有下单用户本人可见。订单不存在与越权统一返回 null（API 侧 404），
/// 避免通过响应差异探测他人订单是否存在。
/// </summary>
public sealed class GetOrderQueryHandler(
    IOrderReadRepository orders,
    ILogger<GetOrderQueryHandler> logger)
    : IRequestHandler<GetOrderQuery, OrderDto?>
{
    public async ValueTask<OrderDto?> Handle(
        GetOrderQuery request,
        CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(request.OrderId, cancellationToken);

        if (order is null || order.UserId != request.UserId)
        {
            logger.LogWarning(
                "订单 {OrderId} 不存在或不属于用户 {UserId}。",
                request.OrderId,
                request.UserId);
            return null;
        }

        return order;
    }
}
