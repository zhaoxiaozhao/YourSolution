using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace YourSolution.Orders.Infrastructure.Persistence;

/// <summary>供 dotnet-ef 在设计时创建 Orders 上下文，无需启动 API。</summary>
public sealed class OrdersDbContextFactory : IDesignTimeDbContextFactory<OrdersDbContext>
{
    private const string DefaultConnectionString =
        "Host=localhost;Port=5433;Database=yoursolution_orders;Username=postgres;Password=postgres";

    public OrdersDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("YOURSOLUTION_DB") ?? DefaultConnectionString;

        var options = new DbContextOptionsBuilder<OrdersDbContext>()
            .UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", OrdersDbContext.Schema))
            .Options;

        return new OrdersDbContext(options);
    }
}
