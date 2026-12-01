using Microsoft.EntityFrameworkCore;
using YourSolution.Billing.Application.Abstractions;
using YourSolution.Billing.Application.Exceptions;
using YourSolution.Billing.Domain;

namespace YourSolution.Billing.Infrastructure.Persistence;

public sealed class BillingDbContext(DbContextOptions<BillingDbContext> options)
    : DbContext(options), IInvoiceUnitOfWork
{
    public const string Schema = "billing";

    public DbSet<Invoice> Invoices => Set<Invoice>();

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (InvoiceUniqueConstraint.IsDuplicateOrderInvoice(exception))
        {
            // 并发重复消息触发唯一键兜底：翻译为应用层异常，由消费端按幂等成功处理。
            var orderId = exception.Entries
                .Select(entry => entry.Entity)
                .OfType<Invoice>()
                .Select(invoice => invoice.OrderId)
                .FirstOrDefault();

            throw new DuplicateInvoiceException(orderId);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BillingDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
