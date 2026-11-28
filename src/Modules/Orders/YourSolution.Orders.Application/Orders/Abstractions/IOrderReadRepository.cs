using YourSolution.Orders.Application.Orders.Dtos;

namespace YourSolution.Orders.Application.Orders.Abstractions;

/// <summary>查询侧仓储：直接返回读模型，避免把 IQueryable 泄漏到应用层。</summary>
public interface IOrderReadRepository
{
    Task<OrderDto?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default);
}
