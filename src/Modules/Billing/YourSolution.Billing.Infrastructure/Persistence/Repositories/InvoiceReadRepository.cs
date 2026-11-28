using Microsoft.EntityFrameworkCore;
using YourSolution.Billing.Application.Abstractions;
using YourSolution.Billing.Contracts;

namespace YourSolution.Billing.Infrastructure.Persistence.Repositories;

internal sealed class InvoiceReadRepository(BillingDbContext dbContext) : IInvoiceReadRepository
{
    public async Task<InvoiceSummary?> GetByIdAsync(Guid invoiceId, CancellationToken cancellationToken = default)
    {
        var invoice = await dbContext.Invoices
            .AsNoTracking()
            .FirstOrDefaultAsync(entity => entity.Id == invoiceId, cancellationToken);

        return invoice is null ? null : Map(invoice);
    }

    public async Task<InvoiceSummary?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var invoice = await dbContext.Invoices
            .AsNoTracking()
            .FirstOrDefaultAsync(entity => entity.OrderId == orderId, cancellationToken);

        return invoice is null ? null : Map(invoice);
    }

    private static InvoiceSummary Map(Domain.Invoice invoice)
        => new(
            invoice.Id,
            invoice.OrderId,
            invoice.CustomerName,
            invoice.Status.ToString(),
            invoice.Amount.Amount,
            invoice.Amount.Currency,
            invoice.IssuedAt,
            invoice.VoidedAt);
}
