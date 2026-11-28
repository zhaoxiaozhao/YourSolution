using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using YourSolution.BuildingBlocks.Observability;

namespace YourSolution.BuildingBlocks.Messaging;

/// <summary>
/// RabbitMQ 消费基类：声明队列与死信队列、手动 ack、失败转死信、断线自动重连。
/// 子类只需实现事件类型到处理器的分派。
/// </summary>
public abstract class RabbitMqEventConsumerBase(
    IConfiguration configuration,
    ILogger logger) : BackgroundService
{
    private static readonly TimeSpan ReconnectDelay = TimeSpan.FromSeconds(5);

    private static readonly ActivitySource ActivitySource = new(TelemetryNames.MessagingActivitySource);

    protected abstract string QueueName { get; }

    protected abstract IReadOnlyCollection<string> RoutingKeys { get; }

    protected abstract Task DispatchAsync(string eventType, string payload, CancellationToken cancellationToken);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (bool.TryParse(configuration["Messaging:ConsumerEnabled"], out var enabled) && !enabled)
        {
            logger.LogInformation("消息消费已禁用（Messaging:ConsumerEnabled=false），跳过 {Queue}。", QueueName);
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "RabbitMQ 消费者异常，{Delay} 秒后重连。", ReconnectDelay.TotalSeconds);

                try
                {
                    await Task.Delay(ReconnectDelay, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    private async Task ConsumeAsync(CancellationToken cancellationToken)
    {
        var options = MessagingOptions.From(configuration);

        var factory = new ConnectionFactory
        {
            HostName = options.Host,
            Port = options.Port,
            UserName = options.UserName,
            Password = options.Password,
            VirtualHost = options.VirtualHost
        };

        await using var connection = await factory.CreateConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        await channel.ExchangeDeclareAsync(
            exchange: options.Exchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        var deadLetterQueue = $"{QueueName}.dlq";
        var queueArguments = new Dictionary<string, object?>
        {
            ["x-dead-letter-exchange"] = string.Empty,
            ["x-dead-letter-routing-key"] = deadLetterQueue
        };

        await channel.QueueDeclareAsync(QueueName, durable: true, exclusive: false, autoDelete: false, arguments: queueArguments, cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync(deadLetterQueue, durable: true, exclusive: false, autoDelete: false, arguments: null, cancellationToken: cancellationToken);

        foreach (var routingKey in RoutingKeys)
        {
            await channel.QueueBindAsync(QueueName, options.Exchange, routingKey, arguments: null, cancellationToken: cancellationToken);
        }

        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 10, global: false, cancellationToken: cancellationToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            var parentContext = TraceContextPropagation.Extract(eventArgs.BasicProperties.Headers);
            using var activity = ActivitySource.StartActivity(
                $"{eventArgs.RoutingKey} process",
                ActivityKind.Consumer,
                parentContext);

            activity?.SetTag("messaging.system", "rabbitmq");
            activity?.SetTag("messaging.operation", "process");
            activity?.SetTag("messaging.rabbitmq.routing_key", eventArgs.RoutingKey);
            activity?.SetTag("messaging.message.delivery_tag", eventArgs.DeliveryTag);

            try
            {
                var payload = Encoding.UTF8.GetString(eventArgs.Body.Span);
                await DispatchAsync(eventArgs.RoutingKey, payload, cancellationToken);
                activity?.SetStatus(ActivityStatusCode.Ok);
                await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false, cancellationToken);
            }
            catch (Exception exception)
            {
                activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
                logger.LogError(exception, "消息处理失败，转入死信队列：{RoutingKey}", eventArgs.RoutingKey);
                await channel.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: false, cancellationToken);
            }
        };

        await channel.BasicConsumeAsync(QueueName, autoAck: false, consumer: consumer, cancellationToken: cancellationToken);
        logger.LogInformation("RabbitMQ 消费者已启动：queue={Queue} keys={Keys}", QueueName, string.Join(',', RoutingKeys));

        while (!cancellationToken.IsCancellationRequested && connection.IsOpen)
        {
            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
        }
    }
}
