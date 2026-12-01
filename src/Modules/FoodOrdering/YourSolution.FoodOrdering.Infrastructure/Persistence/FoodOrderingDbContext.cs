using Microsoft.EntityFrameworkCore;
using Npgsql;
using YourSolution.BuildingBlocks.Domain;
using YourSolution.FoodOrdering.Application.Abstractions;
using YourSolution.FoodOrdering.Domain.Orders;

namespace YourSolution.FoodOrdering.Infrastructure.Persistence;

public sealed class FoodOrderingDbContext(DbContextOptions<FoodOrderingDbContext> options)
    : DbContext(options), IUnitOfWork
{
    public const string Schema = "foodordering";

    public DbSet<Order> Orders => Set<Order>();

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsDuplicateOrderNo(exception))
        {
            // 并发下订单号撞车：唯一索引兜底，翻译为领域冲突（409）。
            throw new DomainException("订单号已存在，请重试。");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FoodOrderingDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }

    private static bool IsDuplicateOrderNo(DbUpdateException exception)
        => exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "ux_orders_order_no"
        };
}
