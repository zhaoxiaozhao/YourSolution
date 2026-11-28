namespace YourSolution.Orders.Domain.Orders;

/// <summary>订单仓储契约，定义在领域层，由基础设施层实现。</summary>
public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default);

    Task AddAsync(Order order, CancellationToken cancellationToken = default);
}
