using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using YourSolution.FoodOrdering.Api;
using YourSolution.FoodOrdering.Infrastructure.Persistence;

namespace YourSolution.FoodOrdering.Api.FunctionalTests;

/// <summary>FoodOrdering 服务测试宿主：InMemory 数据库，不连 PostgreSQL。</summary>
public sealed class FoodOrderingApiFactory : WebApplicationFactory<ApiMarker>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Observability:Enabled", "false");

        var databaseName = $"foodordering-tests-{Guid.NewGuid()}";

        builder.ConfigureServices(services =>
        {
            RemoveEfCoreServices(services);
            services.AddDbContext<FoodOrderingDbContext>(options => options.UseInMemoryDatabase(databaseName));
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
