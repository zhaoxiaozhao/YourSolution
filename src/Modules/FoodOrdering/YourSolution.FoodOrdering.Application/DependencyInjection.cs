using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using YourSolution.FoodOrdering.Application.Abstractions;
using YourSolution.FoodOrdering.Application.Common.DomainEvents;

namespace YourSolution.FoodOrdering.Application;

public static class DependencyInjection
{
    /// <summary>只注册本模块的验证器与领域事件分发器；通用管道由 BuildingBlocks 注册。</summary>
    public static IServiceCollection AddFoodOrderingApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

        return services;
    }
}
