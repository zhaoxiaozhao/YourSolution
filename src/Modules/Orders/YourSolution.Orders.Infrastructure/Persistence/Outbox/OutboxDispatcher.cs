using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using YourSolution.BuildingBlocks.Messaging;
using YourSolution.BuildingBlocks.Observability;

namespace YourSolution.Orders.Infrastructure.Persistence.Outbox;

/// <summary>
/// Outbox 投递器：轮询未处理消息并发布到 RabbitMQ。
/// publisher confirm 成功后才标记 processed；失败累加重试次数。
/// </summary>
internal sealed class OutboxDispatcher(
    IServiceScopeFactory scopeFactory,
    IEventBus eventBus,
    ILogger<OutboxDispatcher> logger) : BackgroundService
{
    private const int MaxRetryCount = 5;
    private const int BatchSize = 50;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);
    private static readonly ActivitySource ActivitySource = new(TelemetryNames.MessagingActivitySource);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(PollInterval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DispatchPendingAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Outbox 批处理失败");
            }

            try
            {
                await timer.WaitForNextTickAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task DispatchPendingAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();

        // 抢占批次：PostgreSQL 下 FOR UPDATE SKIP LOCKED 的行锁必须由显式事务持有到提交，
        // 发布成功标记 processed 与抢占在同一事务内完成，多副本各自领取不同批次。
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var messages = await OutboxClaimQuery
            .Claimable(dbContext, MaxRetryCount, BatchSize)
            .ToListAsync(cancellationToken);

        if (messages.Count == 0)
        {
            return;
        }

        foreach (var message in messages)
        {
            var parentContext = default(ActivityContext);
            if (!string.IsNullOrEmpty(message.TraceParent))
            {
                ActivityContext.TryParse(message.TraceParent, message.TraceState, out parentContext);
            }

            using var activity = ActivitySource.StartActivity(
                $"{message.Type} dispatch",
                ActivityKind.Internal,
                parentContext);

            activity?.SetTag("outbox.message_id", message.Id);
            activity?.SetTag("outbox.type", message.Type);
            activity?.SetTag("outbox.retry_count", message.RetryCount);

            try
            {
                await eventBus.PublishAsync(message.Type, message.Payload, cancellationToken);
                activity?.SetStatus(ActivityStatusCode.Ok);
                message.MarkProcessed();
            }
            catch (Exception exception)
            {
                activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
                message.MarkFailed(exception.Message);
                logger.LogWarning(exception, "事件发布失败：{Type}", message.Type);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
    }
}
