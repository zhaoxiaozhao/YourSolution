using FluentValidation;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using YourSolution.Orders.Application.Abstractions;
using YourSolution.Orders.Application.Common.DomainEvents;

namespace YourSolution.Orders.Application;

public static class DependencyInjection
{
    /// <summary>只注册 Orders 模块自身的验证器与领域事件分发器；通用管道由 BuildingBlocks 注册。</summary>
    public static IServiceCollection AddOrdersApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

        return services;
    }
}
