using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace YourSolution.FoodOrdering.Infrastructure.Persistence;

/// <summary>供 dotnet-ef 在设计时创建 FoodOrdering 上下文，无需启动 API。</summary>
public sealed class FoodOrderingDbContextFactory : IDesignTimeDbContextFactory<FoodOrderingDbContext>
{
    private const string DefaultConnectionString =
        "Host=localhost;Port=5433;Database=yoursolution_foodordering;Username=postgres;Password=postgres";

    public FoodOrderingDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("YOURSOLUTION_FOODORDERING_DB") ?? DefaultConnectionString;

        var options = new DbContextOptionsBuilder<FoodOrderingDbContext>()
            .UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", FoodOrderingDbContext.Schema))
            .Options;

        return new FoodOrderingDbContext(options);
    }
}
