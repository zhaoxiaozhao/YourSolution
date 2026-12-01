using Microsoft.EntityFrameworkCore;
using YourSolution.FoodOrdering.Application.Abstractions;
using YourSolution.FoodOrdering.Application.Orders.Dtos;
using YourSolution.FoodOrdering.Domain.Orders;

namespace YourSolution.FoodOrdering.Infrastructure.Persistence.Repositories;

internal sealed class OrderReadRepository(FoodOrderingDbContext dbContext) : IOrderReadRepository
{
    public async Task<OrderDto?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await dbContext.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(entity => entity.Id == orderId, cancellationToken);

        if (order is null)
        {
            return null;
        }

        return new OrderDto(
            order.Id,
            order.OrderNo,
            order.UserId,
            order.MerchantId,
            order.Status.ToCode(),
            order.Note,
            new DeliveryDto(order.Delivery.ReceiverName, order.Delivery.Phone, order.Delivery.Address),
            order.Items
                .Select(item => new OrderItemDto(
                    item.ProductId,
                    item.ProductName,
                    item.UnitPrice.Amount,
                    item.Quantity,
                    item.LineTotal.Amount))
                .ToArray(),
            order.ItemsTotal.Amount,
            order.DiscountTotalAmount,
            order.TotalAmount.Amount,
            order.Currency,
            order.CreatedAt);
    }
}
