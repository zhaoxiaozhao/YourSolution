using Microsoft.EntityFrameworkCore;
using YourSolution.Billing.Domain;

namespace YourSolution.Billing.Infrastructure.Persistence.Repositories;

internal sealed class InvoiceRepository(BillingDbContext dbContext) : IInvoiceRepository
{
    public Task<Invoice?> GetByIdAsync(Guid invoiceId, CancellationToken cancellationToken = default)
        => dbContext.Invoices.FirstOrDefaultAsync(invoice => invoice.Id == invoiceId, cancellationToken);

    public Task<Invoice?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default)
        => dbContext.Invoices.FirstOrDefaultAsync(invoice => invoice.OrderId == orderId, cancellationToken);

    public async Task AddAsync(Invoice invoice, CancellationToken cancellationToken = default)
        => await dbContext.Invoices.AddAsync(invoice, cancellationToken);
}
