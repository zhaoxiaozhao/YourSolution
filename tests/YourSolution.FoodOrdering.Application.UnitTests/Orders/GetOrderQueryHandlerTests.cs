using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using YourSolution.FoodOrdering.Application.Orders.Dtos;
using YourSolution.FoodOrdering.Application.Orders.Queries.GetOrder;
using YourSolution.FoodOrdering.Application.UnitTests.Fakes;

namespace YourSolution.FoodOrdering.Application.UnitTests.Orders;

public sealed class GetOrderQueryHandlerTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();

    private static OrderDto Order(Guid userId)
        => new(
            Guid.NewGuid(),
            "20261201043000123456",
            userId,
            Guid.NewGuid(),
            "PENDING_PAYMENT",
            null,
            new DeliveryDto("张三", "13800138000", "上海市浦东新区 1 号"),
            [new OrderItemDto(Guid.NewGuid(), "宫保鸡丁", 12.50m, 2, 25.00m)],
            25.00m,
            0.00m,
            29.00m,
            "CNY",
            DateTimeOffset.UtcNow);

    private static GetOrderQueryHandler CreateHandler(OrderDto? order)
        => new(
            new FakeOrderReadRepository { Order = order },
            NullLogger<GetOrderQueryHandler>.Instance);

    [Fact]
    public async Task Handle_WhenOrderBelongsToUser_ReturnsOrder()
    {
        var order = Order(OwnerId);

        var result = await CreateHandler(order).Handle(new GetOrderQuery(order.Id, OwnerId), CancellationToken.None);

        result.ShouldNotBeNull();
        result!.Id.ShouldBe(order.Id);
    }

    [Fact]
    public async Task Handle_WhenOrderBelongsToAnotherUser_ReturnsNull()
    {
        var order = Order(OwnerId);

        var result = await CreateHandler(order).Handle(new GetOrderQuery(order.Id, Guid.NewGuid()), CancellationToken.None);

        result.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_WhenOrderNotFound_ReturnsNull()
    {
        var result = await CreateHandler(null).Handle(new GetOrderQuery(Guid.NewGuid(), OwnerId), CancellationToken.None);

        result.ShouldBeNull();
    }
}
