using System.Globalization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using YourSolution.Billing.Infrastructure.Persistence;
using YourSolution.Billing.Worker;
using YourSolution.Orders.Infrastructure.Persistence;

namespace YourSolution.EndToEndTests;

/// <summary>
/// 真实容器编排：两个独立 PostgreSQL（orders / billing）+ RabbitMQ，
/// 两个服务各自独立启动，验证「下单 → Outbox → RabbitMQ → 开票」跨服务链路。
/// </summary>
public sealed class CrossServiceFixture : IAsyncLifetime
{
    private const string RabbitUser = "yoursolution";
    private const string RabbitPassword = "yoursolution";

    private readonly PostgreSqlContainer _ordersDatabase = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("orders")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private readonly PostgreSqlContainer _billingDatabase = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("billing")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:3-management-alpine")
        .WithUsername(RabbitUser)
        .WithPassword(RabbitPassword)
        .Build();

    private WebApplicationFactory<YourSolution.Orders.Api.ApiMarker> _ordersFactory = null!;
    private WebApplicationFactory<YourSolution.Billing.Api.ApiMarker> _billingFactory = null!;
    private IHost _billingWorker = null!;

    public HttpClient OrdersClient { get; private set; } = null!;

    public HttpClient BillingClient { get; private set; } = null!;

    public IServiceProvider OrdersServices => _ordersFactory.Services;

    public string OrdersConnectionString => _ordersDatabase.GetConnectionString();

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_ordersDatabase.StartAsync(), _billingDatabase.StartAsync(), _rabbitMq.StartAsync());

        await MigrateOrdersAsync();
        await MigrateBillingAsync();

        var rabbitHost = _rabbitMq.Hostname;
        var rabbitPort = _rabbitMq.GetMappedPublicPort(5672);

        _ordersFactory = new OrdersServiceFactory(_ordersDatabase.GetConnectionString(), rabbitHost, rabbitPort);
        _billingFactory = new BillingServiceFactory(_billingDatabase.GetConnectionString(), rabbitHost, rabbitPort);

        OrdersClient = _ordersFactory.CreateClient();
        BillingClient = _billingFactory.CreateClient();

        _billingWorker = BillingWorkerHost.Build([], new Dictionary<string, string?>
        {
            ["ConnectionStrings:BillingDb"] = _billingDatabase.GetConnectionString(),
            ["RabbitMq:Host"] = rabbitHost,
            ["RabbitMq:Port"] = rabbitPort.ToString(CultureInfo.InvariantCulture),
            ["RabbitMq:UserName"] = RabbitUser,
            ["RabbitMq:Password"] = RabbitPassword,
            ["Observability:Enabled"] = "false",
            ["Messaging:ConsumerEnabled"] = "true"
        });

        await _billingWorker.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await _billingWorker.StopAsync();
        _billingWorker.Dispose();

        OrdersClient.Dispose();
        BillingClient.Dispose();

        await _ordersFactory.DisposeAsync();
        await _billingFactory.DisposeAsync();

        await _rabbitMq.DisposeAsync();
        await _billingDatabase.DisposeAsync();
        await _ordersDatabase.DisposeAsync();
    }

    private async Task MigrateOrdersAsync()
    {
        var options = new DbContextOptionsBuilder<OrdersDbContext>()
            .UseNpgsql(_ordersDatabase.GetConnectionString(), npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", OrdersDbContext.Schema))
            .Options;

        await using var dbContext = new OrdersDbContext(options);
        await dbContext.Database.MigrateAsync();
    }

    private async Task MigrateBillingAsync()
    {
        var options = new DbContextOptionsBuilder<BillingDbContext>()
            .UseNpgsql(_billingDatabase.GetConnectionString(), npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", BillingDbContext.Schema))
            .Options;

        await using var dbContext = new BillingDbContext(options);
        await dbContext.Database.MigrateAsync();
    }

    private sealed class OrdersServiceFactory(string connectionString, string rabbitHost, int rabbitPort)
        : WebApplicationFactory<YourSolution.Orders.Api.ApiMarker>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:OrdersDb"] = connectionString,
                    ["RabbitMq:Host"] = rabbitHost,
                    ["RabbitMq:Port"] = rabbitPort.ToString(CultureInfo.InvariantCulture),
                    ["RabbitMq:UserName"] = RabbitUser,
                    ["RabbitMq:Password"] = RabbitPassword,
                    ["Observability:Enabled"] = "false"
                }));

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IExceptionHandler>();
                services.AddExceptionHandler<DiagnosticExceptionHandler>();
            });

            builder.ConfigureLogging(logging =>
            {
                logging.AddSimpleConsole(options => options.SingleLine = true);
                logging.SetMinimumLevel(LogLevel.Information);
            });
        }
    }

    private sealed class BillingServiceFactory(string connectionString, string rabbitHost, int rabbitPort)
        : WebApplicationFactory<YourSolution.Billing.Api.ApiMarker>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:BillingDb"] = connectionString,
                    ["RabbitMq:Host"] = rabbitHost,
                    ["RabbitMq:Port"] = rabbitPort.ToString(CultureInfo.InvariantCulture),
                    ["RabbitMq:UserName"] = RabbitUser,
                    ["RabbitMq:Password"] = RabbitPassword,
                    ["Observability:Enabled"] = "false"
                }));

            builder.ConfigureLogging(logging =>
            {
                logging.AddSimpleConsole(options => options.SingleLine = true);
                logging.SetMinimumLevel(LogLevel.Information);
            });
        }
    }
}
