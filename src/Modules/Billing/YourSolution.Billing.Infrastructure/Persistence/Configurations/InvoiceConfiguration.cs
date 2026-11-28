using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YourSolution.Billing.Domain;

namespace YourSolution.Billing.Infrastructure.Persistence.Configurations;

internal sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("invoices");
        builder.HasKey(invoice => invoice.Id);

        builder.Property(invoice => invoice.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(invoice => invoice.OrderId)
            .HasColumnName("order_id")
            .IsRequired();

        builder.Property(invoice => invoice.CustomerName)
            .HasColumnName("customer_name")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(invoice => invoice.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(invoice => invoice.IssuedAt)
            .HasColumnName("issued_at")
            .IsRequired();

        builder.Property(invoice => invoice.VoidedAt)
            .HasColumnName("voided_at");

        builder.OwnsOne(invoice => invoice.Amount, amount =>
        {
            amount.Property(value => value.Amount)
                .HasColumnName("amount")
                .HasPrecision(18, 2)
                .IsRequired();

            amount.Property(value => value.Currency)
                .HasColumnName("currency")
                .HasMaxLength(3)
                .IsRequired();
        });

        // 幂等兜底：同一订单只能开具一张发票
        builder.HasIndex(invoice => invoice.OrderId)
            .IsUnique()
            .HasDatabaseName("ux_invoices_order_id");
    }
}
