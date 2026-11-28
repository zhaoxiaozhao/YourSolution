using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using YourSolution.Billing.Application;
using YourSolution.Billing.Application.Abstractions;
using YourSolution.Billing.Domain;
using YourSolution.Billing.Infrastructure.Persistence;
using YourSolution.Billing.Infrastructure.Persistence.Repositories;

namespace YourSolution.Billing.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "BillingDb";

    public static IServiceCollection AddBillingModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<BillingDbContext>((serviceProvider, options) =>
        {
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString(ConnectionStringName)
                ?? throw new InvalidOperationException($"缺少连接字符串 ConnectionStrings:{ConnectionStringName}。");

            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", BillingDbContext.Schema));
        });

        services.AddScoped<IInvoiceRepository, InvoiceRepository>();
        services.AddScoped<IInvoiceReadRepository, InvoiceReadRepository>();
        services.AddScoped<IInvoiceUnitOfWork>(provider => provider.GetRequiredService<BillingDbContext>());

        services.AddBillingApplication();

        return services;
    }
}
