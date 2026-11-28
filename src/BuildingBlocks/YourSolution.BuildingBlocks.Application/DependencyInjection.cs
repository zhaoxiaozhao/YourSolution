using FluentValidation;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using YourSolution.BuildingBlocks.Application.Behaviors;

namespace YourSolution.BuildingBlocks.Application;

public static class DependencyInjection
{
    /// <summary>全进程只注册一次：校验管道对所有模块的消息生效。</summary>
    public static IServiceCollection AddBuildingBlocks(this IServiceCollection services)
    {
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        return services;
    }
}
