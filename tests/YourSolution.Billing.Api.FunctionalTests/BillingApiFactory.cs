using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using YourSolution.Billing.Api;
using YourSolution.Billing.Infrastructure.Persistence;

namespace YourSolution.Billing.Api.FunctionalTests;

/// <summary>Billing 服务测试宿主：InMemory 数据库。</summary>
public sealed class BillingApiFactory : WebApplicationFactory<ApiMarker>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Observability:Enabled", "false");

        var databaseName = $"billing-tests-{Guid.NewGuid()}";

        builder.ConfigureServices(services =>
        {
            RemoveEfCoreServices(services);
            services.AddDbContext<BillingDbContext>(options => options.UseInMemoryDatabase(databaseName));
        });
    }

    private static void RemoveEfCoreServices(IServiceCollection services)
    {
        var descriptors = services
            .Where(descriptor => descriptor.ServiceType.FullName is { } typeName
                                 && (typeName.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
                                     || typeName.StartsWith("Npgsql.EntityFrameworkCore", StringComparison.Ordinal)))
            .ToList();

        foreach (var descriptor in descriptors)
        {
            services.Remove(descriptor);
        }
    }
}
