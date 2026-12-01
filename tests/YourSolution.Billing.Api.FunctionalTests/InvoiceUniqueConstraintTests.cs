using Microsoft.EntityFrameworkCore;
using Npgsql;
using Shouldly;
using YourSolution.Billing.Infrastructure.Persistence;

namespace YourSolution.Billing.Api.FunctionalTests;

/// <summary>只有「同一订单重复开票」的唯一索引冲突才可被当作幂等成功处理。</summary>
public sealed class InvoiceUniqueConstraintTests
{
    [Fact]
    public void IsDuplicateOrderInvoice_WithOrderIndexViolation_ReturnsTrue()
    {
        var exception = UniqueViolation(InvoiceUniqueConstraint.IndexName);

        InvoiceUniqueConstraint.IsDuplicateOrderInvoice(exception).ShouldBeTrue();
    }

    [Fact]
    public void IsDuplicateOrderInvoice_WithOtherUniqueViolation_ReturnsFalse()
    {
        var exception = UniqueViolation("ux_other_constraint");

        InvoiceUniqueConstraint.IsDuplicateOrderInvoice(exception).ShouldBeFalse();
    }

    [Fact]
    public void IsDuplicateOrderInvoice_WithNonPostgresInnerException_ReturnsFalse()
    {
        var exception = new DbUpdateException("save failed", new InvalidOperationException("boom"));

        InvoiceUniqueConstraint.IsDuplicateOrderInvoice(exception).ShouldBeFalse();
    }

    private static DbUpdateException UniqueViolation(string constraintName)
        => new(
            "save failed",
            new PostgresException(
                "duplicate key value violates unique constraint",
                "ERROR",
                "ERROR",
                PostgresErrorCodes.UniqueViolation,
                constraintName: constraintName));
}
