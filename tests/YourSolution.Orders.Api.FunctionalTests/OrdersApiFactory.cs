using System.Collections.Concurrent;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using YourSolution.BuildingBlocks.Messaging;
using YourSolution.Orders.Api;
using YourSolution.Orders.Infrastructure.Persistence;

namespace YourSolution.Orders.Api.FunctionalTests;

/// <summary>Orders 服务测试宿主：InMemory 数据库 + 记录型事件总线（不连 RabbitMQ）。</summary>
public sealed class OrdersApiFactory : WebApplicationFactory<ApiMarker>
{
    public RecordingEventBus EventBus { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Observability:Enabled", "false");

        var databaseName = $"orders-tests-{Guid.NewGuid()}";

        builder.ConfigureServices(services =>
        {
            RemoveEfCoreServices(services);
            services.RemoveAll<IEventBus>();

            services.AddDbContext<OrdersDbContext>(options => options.UseInMemoryDatabase(databaseName));
            services.AddSingleton<IEventBus>(EventBus);
        });
    }

    private static void RemoveEfCoreServices(IServiceCollection services)
    {
        var descriptors = services
            .Where(descriptor => descriptor.ServiceType.FullName is { } typeName
                                 && (typeName.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
                                     || typeName.StartsWith("Npgsql.EntityFrameworkCore", StringComparison.Ordinal)))
            .ToList();

        foreach (var descriptor in descriptors)
        {
            services.Remove(descriptor);
        }
    }
}

public sealed class RecordingEventBus : IEventBus
{
    public ConcurrentQueue<(string EventType, string Payload)> Messages { get; } = new();

    public Task PublishAsync(string eventType, string payload, CancellationToken cancellationToken = default)
    {
        Messages.Enqueue((eventType, payload));
        return Task.CompletedTask;
    }
}
