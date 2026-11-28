using Microsoft.EntityFrameworkCore;
using YourSolution.Orders.Domain.Orders;
using YourSolution.Orders.Infrastructure.Persistence;

namespace YourSolution.Orders.Api.FunctionalTests;

public sealed class PersistenceSmokeTests
{
    [Fact]
    public void Order_CanBePersistedAndReadBack()
    {
        var options = new DbContextOptionsBuilder<OrdersDbContext>()
            .UseInMemoryDatabase($"orders-smoke-{Guid.NewGuid()}")
            .Options;

        using var dbContext = new OrdersDbContext(options);

        var order = Order.Create("张三", "CNY", [new OrderLineDraft("键盘", 10m, 2)]);
        dbContext.Orders.Add(order);
        dbContext.SaveChanges();

        var reloaded = dbContext.Orders.Single(entity => entity.Id == order.Id);
        Assert.Single(reloaded.Lines);
    }
}
