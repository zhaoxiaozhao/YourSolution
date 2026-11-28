using System.Diagnostics;
using System.Text;
using RabbitMQ.Client;
using YourSolution.BuildingBlocks.Observability;

namespace YourSolution.BuildingBlocks.Messaging;

/// <summary>
/// RabbitMQ 发布端：topic exchange + 持久化消息 + publisher confirm。
/// confirm 通过后才返回，保证 Outbox 标记 processed 时消息已到达 broker。
/// </summary>
public sealed class RabbitMqEventBus(MessagingOptions options) : IEventBus, IAsyncDisposable
{
    private static readonly ActivitySource ActivitySource = new(TelemetryNames.MessagingActivitySource);

    private readonly SemaphoreSlim _lock = new(1, 1);
    private IConnection? _connection;
    private IChannel? _channel;

    public async Task PublishAsync(string eventType, string payload, CancellationToken cancellationToken = default)
    {
        var channel = await GetChannelAsync(cancellationToken);

        using var activity = ActivitySource.StartActivity($"{eventType} publish", ActivityKind.Producer);
        activity?.SetTag("messaging.system", "rabbitmq");
        activity?.SetTag("messaging.operation", "publish");
        activity?.SetTag("messaging.destination.name", options.Exchange);
        activity?.SetTag("messaging.rabbitmq.routing_key", eventType);

        var headers = new Dictionary<string, object?> { ["eventType"] = eventType };
        if (activity is not null)
        {
            TraceContextPropagation.Inject(activity, headers);
        }

        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json",
            Headers = headers
        };

        await channel.BasicPublishAsync(
            exchange: options.Exchange,
            routingKey: eventType,
            mandatory: false,
            basicProperties: properties,
            body: Encoding.UTF8.GetBytes(payload),
            cancellationToken: cancellationToken);
    }

    private async Task<IChannel> GetChannelAsync(CancellationToken cancellationToken)
    {
        if (_channel is { IsOpen: true })
        {
            return _channel;
        }

        await _lock.WaitAsync(cancellationToken);

        try
        {
            if (_channel is { IsOpen: true })
            {
                return _channel;
            }

            var factory = new ConnectionFactory
            {
                HostName = options.Host,
                Port = options.Port,
                UserName = options.UserName,
                Password = options.Password,
                VirtualHost = options.VirtualHost
            };

            _connection = await factory.CreateConnectionAsync(cancellationToken);
            _channel = await _connection.CreateChannelAsync(
                new CreateChannelOptions(
                    publisherConfirmationsEnabled: true,
                    publisherConfirmationTrackingEnabled: true),
                cancellationToken);

            await _channel.ExchangeDeclareAsync(
                exchange: options.Exchange,
                type: ExchangeType.Topic,
                durable: true,
                autoDelete: false,
                arguments: null,
                cancellationToken: cancellationToken);

            return _channel;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null)
        {
            await _channel.DisposeAsync();
        }

        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }

        _lock.Dispose();
    }
}
