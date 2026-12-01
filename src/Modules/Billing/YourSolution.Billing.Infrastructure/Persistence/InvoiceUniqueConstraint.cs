using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace YourSolution.Billing.Infrastructure.Persistence;

/// <summary>
/// 识别「同一订单重复开票」的唯一键冲突，供消费端按幂等成功处理。
/// 只匹配 <c>ux_invoices_order_id</c>，其它唯一冲突照常抛出。
/// </summary>
public static class InvoiceUniqueConstraint
{
    public const string IndexName = "ux_invoices_order_id";

    public static bool IsDuplicateOrderInvoice(DbUpdateException exception)
        => exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: IndexName
        };
}
