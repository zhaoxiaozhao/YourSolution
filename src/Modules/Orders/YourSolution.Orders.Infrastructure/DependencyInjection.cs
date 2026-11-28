using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using YourSolution.Orders.Application;
using YourSolution.Orders.Application.Abstractions;
using YourSolution.Orders.Application.Orders.Abstractions;
using YourSolution.Orders.Domain.Orders;
using YourSolution.Orders.Infrastructure.Persistence;
using YourSolution.Orders.Infrastructure.Persistence.Outbox;
using YourSolution.Orders.Infrastructure.Persistence.Repositories;

namespace YourSolution.Orders.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "OrdersDb";

    public static IServiceCollection AddOrdersModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<OrdersDbContext>((serviceProvider, options) =>
        {
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString(ConnectionStringName)
                ?? throw new InvalidOperationException($"缺少连接字符串 ConnectionStrings:{ConnectionStringName}。");

            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", OrdersDbContext.Schema));
        });

        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IOrderReadRepository, OrderReadRepository>();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<OrdersDbContext>());
        services.AddScoped<IIntegrationEventOutbox, OutboxWriter>();
        services.AddHostedService<OutboxDispatcher>();

        services.AddOrdersApplication();

        return services;
    }
}
