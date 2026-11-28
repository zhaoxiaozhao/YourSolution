using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace YourSolution.BuildingBlocks.Messaging;

public static class DependencyInjection
{
    public static IServiceCollection AddRabbitMqMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // 延迟解析配置：宿主可能在注册完成后才合并测试/环境覆盖值
        services.AddSingleton(provider =>
            MessagingOptions.From(provider.GetRequiredService<IConfiguration>()));
        services.AddSingleton<IEventBus, RabbitMqEventBus>();
        return services;
    }
}
