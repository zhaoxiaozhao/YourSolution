using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace YourSolution.Billing.Infrastructure.Persistence;

/// <summary>供 dotnet-ef 在设计时创建 Billing 上下文。</summary>
public sealed class BillingDbContextFactory : IDesignTimeDbContextFactory<BillingDbContext>
{
    private const string DefaultConnectionString =
        "Host=localhost;Port=5433;Database=yoursolution_billing;Username=postgres;Password=postgres";

    public BillingDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("YOURSOLUTION_DB") ?? DefaultConnectionString;

        var options = new DbContextOptionsBuilder<BillingDbContext>()
            .UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", BillingDbContext.Schema))
            .Options;

        return new BillingDbContext(options);
    }
}
