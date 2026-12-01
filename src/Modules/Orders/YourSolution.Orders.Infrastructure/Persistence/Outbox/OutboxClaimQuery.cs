using Microsoft.EntityFrameworkCore;

namespace YourSolution.Orders.Infrastructure.Persistence.Outbox;

/// <summary>
/// 待投递 Outbox 消息的抢占式查询。
/// PostgreSQL 下用 FOR UPDATE SKIP LOCKED 让多个投递副本各自领取不同批次，
/// 避免同一消息被重复发布；非关系型提供程序（测试用 InMemory）退化为普通查询。
/// </summary>
public static class OutboxClaimQuery
{
    public static IQueryable<OutboxMessage> Claimable(
        OrdersDbContext dbContext,
        int maxRetryCount,
        int batchSize)
    {
        if (dbContext.Database.IsNpgsql())
        {
            return dbContext.OutboxMessages.FromSql(
                $"""
                SELECT * FROM orders.outbox_messages
                WHERE processed_at IS NULL AND retry_count < {maxRetryCount}
                ORDER BY occurred_at
                LIMIT {batchSize}
                FOR UPDATE SKIP LOCKED
                """);
        }

        return dbContext.OutboxMessages
            .Where(message => message.ProcessedAt == null && message.RetryCount < maxRetryCount)
            .OrderBy(message => message.OccurredAt)
            .Take(batchSize);
    }
}
