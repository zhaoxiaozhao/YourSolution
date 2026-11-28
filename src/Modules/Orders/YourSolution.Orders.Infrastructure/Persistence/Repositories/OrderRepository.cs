using Microsoft.EntityFrameworkCore;
using YourSolution.Orders.Domain.Orders;

namespace YourSolution.Orders.Infrastructure.Persistence.Repositories;

internal sealed class OrderRepository(OrdersDbContext dbContext) : IOrderRepository
{
    public Task<Order?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default)
        => dbContext.Orders.FirstOrDefaultAsync(order => order.Id == orderId, cancellationToken);

    public async Task AddAsync(Order order, CancellationToken cancellationToken = default)
        => await dbContext.Orders.AddAsync(order, cancellationToken);
}
