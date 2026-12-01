using Microsoft.EntityFrameworkCore;
using Shouldly;
using YourSolution.Orders.Infrastructure.Persistence;
using YourSolution.Orders.Infrastructure.Persistence.Outbox;

namespace YourSolution.Orders.Api.FunctionalTests;

/// <summary>多副本下 Outbox 必须用 FOR UPDATE SKIP LOCKED 抢占批次，避免重复投递。</summary>
public sealed class OutboxClaimQueryTests
{
    [Fact]
    public void Claimable_WithNpgsql_UsesSkipLocked()
    {
        using var dbContext = new OrdersDbContext(new DbContextOptionsBuilder<OrdersDbContext>()
            .UseNpgsql("Host=localhost;Database=orders;Username=test;Password=test")
            .Options);

        var sql = OutboxClaimQuery.Claimable(dbContext, maxRetryCount: 5, batchSize: 50).ToQueryString();

        sql.ShouldContain("FOR UPDATE SKIP LOCKED");
        sql.ShouldContain("processed_at IS NULL");
        sql.ShouldContain("retry_count <");
    }

    [Fact]
    public async Task Claimable_WithInMemory_ReturnsOnlyPendingMessages()
    {
        using var dbContext = new OrdersDbContext(new DbContextOptionsBuilder<OrdersDbContext>()
            .UseInMemoryDatabase($"outbox-claim-{Guid.NewGuid()}")
            .Options);

        var pending = OutboxMessage.Create("orders.order-submitted", "{}", DateTimeOffset.UtcNow);
        var processed = OutboxMessage.Create("orders.order-submitted", "{}", DateTimeOffset.UtcNow);
        processed.MarkProcessed();
        dbContext.OutboxMessages.AddRange(pending, processed);
        await dbContext.SaveChangesAsync();

        var claimed = await OutboxClaimQuery
            .Claimable(dbContext, maxRetryCount: 5, batchSize: 50)
            .ToListAsync();

        claimed.ShouldHaveSingleItem().Id.ShouldBe(pending.Id);
    }
}
