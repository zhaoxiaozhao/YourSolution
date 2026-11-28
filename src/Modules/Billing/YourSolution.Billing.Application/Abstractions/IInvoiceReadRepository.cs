using YourSolution.Billing.Contracts;

namespace YourSolution.Billing.Application.Abstractions;

public interface IInvoiceReadRepository
{
    Task<InvoiceSummary?> GetByIdAsync(Guid invoiceId, CancellationToken cancellationToken = default);

    Task<InvoiceSummary?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);
}
