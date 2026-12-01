namespace YourSolution.FoodOrdering.Application.Abstractions;

/// <summary>工作单元：一次业务用例对应一次事务提交。</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
