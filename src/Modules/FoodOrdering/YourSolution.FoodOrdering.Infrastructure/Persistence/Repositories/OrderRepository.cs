using Microsoft.EntityFrameworkCore;
using YourSolution.FoodOrdering.Domain.Orders;

namespace YourSolution.FoodOrdering.Infrastructure.Persistence.Repositories;

internal sealed class OrderRepository(FoodOrderingDbContext dbContext) : IOrderRepository
{
    public Task<Order?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default)
        => dbContext.Orders.FirstOrDefaultAsync(order => order.Id == orderId, cancellationToken);

    public Task<bool> ExistsByOrderNoAsync(string orderNo, CancellationToken cancellationToken = default)
        => dbContext.Orders.AnyAsync(order => order.OrderNo == orderNo, cancellationToken);

    public async Task AddAsync(Order order, CancellationToken cancellationToken = default)
        => await dbContext.Orders.AddAsync(order, cancellationToken);
}
