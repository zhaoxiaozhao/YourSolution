using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using YourSolution.FoodOrdering.Application;
using YourSolution.FoodOrdering.Application.Abstractions;
using YourSolution.FoodOrdering.Domain.Orders;
using YourSolution.FoodOrdering.Infrastructure.Persistence;
using YourSolution.FoodOrdering.Infrastructure.Persistence.Repositories;

namespace YourSolution.FoodOrdering.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "FoodOrderingDb";

    public static IServiceCollection AddFoodOrderingModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<FoodOrderingDbContext>((serviceProvider, options) =>
        {
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString(ConnectionStringName)
                ?? throw new InvalidOperationException($"缺少连接字符串 ConnectionStrings:{ConnectionStringName}。");

            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", FoodOrderingDbContext.Schema));
        });

        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IOrderReadRepository, OrderReadRepository>();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<FoodOrderingDbContext>());
        services.AddScoped<IOrderNoGenerator, OrderNoGenerator>();

        services.AddFoodOrderingApplication();

        return services;
    }
}
