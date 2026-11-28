using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using YourSolution.Billing.Infrastructure;
using YourSolution.Billing.Worker.Consumers;
using YourSolution.BuildingBlocks.Messaging;
using YourSolution.BuildingBlocks.Observability;

namespace YourSolution.Billing.Worker;

/// <summary>
/// Worker 宿主：只消费订单事件并开票，不暴露 HTTP。
/// 抽出 Build 以便测试在进程内启动同一套装配（并注入 RabbitMQ/数据库覆盖）。
/// </summary>
public static class BillingWorkerHost
{
    public static IHost Build(string[] args, IReadOnlyDictionary<string, string?>? overrides = null)
    {
        var builder = Host.CreateApplicationBuilder(args);

        if (overrides is not null)
        {
            builder.Configuration.AddInMemoryCollection(overrides);
        }

        builder.AddYourSolutionObservability("billing-worker");

        builder.Services.AddRabbitMqMessaging(builder.Configuration);
        builder.Services.AddBillingModule(builder.Configuration);
        builder.Services.AddHostedService<BillingEventConsumer>();

        return builder.Build();
    }
}
