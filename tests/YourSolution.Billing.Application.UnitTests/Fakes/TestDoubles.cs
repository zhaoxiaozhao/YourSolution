using YourSolution.Billing.Application.Abstractions;
using YourSolution.Billing.Contracts;
using YourSolution.Billing.Domain;

namespace YourSolution.Billing.Application.UnitTests.Fakes;

internal sealed class FakeInvoiceRepository : IInvoiceRepository
{
    public Dictionary<Guid, Invoice> Invoices { get; } = [];

    public Task<Invoice?> GetByIdAsync(Guid invoiceId, CancellationToken cancellationToken = default)
        => Task.FromResult(Invoices.GetValueOrDefault(invoiceId));

    public Task<Invoice?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default)
        => Task.FromResult(Invoices.Values.FirstOrDefault(invoice => invoice.OrderId == orderId));

    public Task AddAsync(Invoice invoice, CancellationToken cancellationToken = default)
    {
        Invoices[invoice.Id] = invoice;
        return Task.CompletedTask;
    }
}

internal sealed class FakeInvoiceReadRepository : IInvoiceReadRepository
{
    public InvoiceSummary? ByOrderId { get; set; }

    public InvoiceSummary? ById { get; set; }

    public Task<InvoiceSummary?> GetByIdAsync(Guid invoiceId, CancellationToken cancellationToken = default)
        => Task.FromResult(ById);

    public Task<InvoiceSummary?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default)
        => Task.FromResult(ByOrderId);
}

internal sealed class FakeInvoiceUnitOfWork : IInvoiceUnitOfWork
{
    public int SaveCount { get; private set; }

    public Exception? SaveException { get; set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;

        if (SaveException is not null)
        {
            return Task.FromException<int>(SaveException);
        }

        return Task.FromResult(1);
    }
}
