using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using YourSolution.Billing.Application.Abstractions;
using YourSolution.Billing.Application.EventHandlers;
using YourSolution.BuildingBlocks.Application.Messaging;
using YourSolution.Orders.Contracts;

namespace YourSolution.Billing.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddBillingApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddScoped<IIntegrationEventHandler<OrderSubmittedIntegrationEvent>, OrderSubmittedIntegrationEventHandler>();
        return services;
    }
}
