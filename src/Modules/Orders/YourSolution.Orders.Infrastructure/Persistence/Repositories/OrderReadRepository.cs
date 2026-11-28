using Microsoft.EntityFrameworkCore;
using YourSolution.Orders.Application.Orders.Abstractions;
using YourSolution.Orders.Application.Orders.Dtos;

namespace YourSolution.Orders.Infrastructure.Persistence.Repositories;

internal sealed class OrderReadRepository(OrdersDbContext dbContext) : IOrderReadRepository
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
            order.CustomerName,
            order.Status.ToString(),
            order.Currency,
            order.Total.Amount,
            order.CreatedAt,
            order.Lines
                .Select(line => new OrderLineDto(
                    line.ProductName,
                    line.UnitPrice.Amount,
                    line.Quantity,
                    line.LineTotal.Amount))
                .ToArray());
    }
}
