using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using YourSolution.BuildingBlocks.Application.Messaging;
using YourSolution.BuildingBlocks.Messaging;
using YourSolution.Orders.Contracts;

namespace YourSolution.Billing.Worker.Consumers;

/// <summary>订阅订单提交事件并分派给 Billing 应用层处理器；失败转入死信队列。</summary>
internal sealed class BillingEventConsumer(
    IConfiguration configuration,
    IServiceScopeFactory scopeFactory,
    ILogger<BillingEventConsumer> logger)
    : RabbitMqEventConsumerBase(configuration, logger)
{
    protected override string QueueName => "billing.order-submitted";

    protected override IReadOnlyCollection<string> RoutingKeys => [OrderSubmittedIntegrationEvent.TypeName];

    protected override async Task DispatchAsync(
        string eventType,
        string payload,
        CancellationToken cancellationToken)
    {
        switch (eventType)
        {
            case OrderSubmittedIntegrationEvent.TypeName:
            {
                var integrationEvent = JsonSerializer.Deserialize<OrderSubmittedIntegrationEvent>(payload)
                                       ?? throw new InvalidOperationException("事件载荷反序列化失败。");

                using var scope = scopeFactory.CreateScope();
                var handlers = scope.ServiceProvider
                    .GetServices<IIntegrationEventHandler<OrderSubmittedIntegrationEvent>>();

                foreach (var handler in handlers)
                {
                    await handler.HandleAsync(integrationEvent, cancellationToken);
                }

                break;
            }

            default:
                throw new NotSupportedException($"未注册的事件类型：{eventType}");
        }
    }
}
