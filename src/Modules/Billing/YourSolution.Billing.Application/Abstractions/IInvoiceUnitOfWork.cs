namespace YourSolution.Billing.Application.Abstractions;

/// <summary>Billing 模块的工作单元，与 Orders 的同名抽象互不影响。</summary>
public interface IInvoiceUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
