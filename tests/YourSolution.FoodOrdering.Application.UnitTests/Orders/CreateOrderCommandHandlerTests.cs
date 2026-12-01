using Shouldly;
using YourSolution.BuildingBlocks.Domain;
using YourSolution.FoodOrdering.Application.Orders.Commands.CreateOrder;
using YourSolution.FoodOrdering.Application.UnitTests.Fakes;

namespace YourSolution.FoodOrdering.Application.UnitTests.Orders;

public sealed class CreateOrderCommandHandlerTests
{
    private const string OrderNo = "20261201043000123456";
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid MerchantId = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 4, 30, 0, TimeSpan.Zero);

    private readonly FakeOrderRepository _orders = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeDomainEventDispatcher _dispatcher = new();

    private CreateOrderCommandHandler CreateHandler(params string[] orderNos)
        => new(
            _orders,
            new FakeOrderNoGenerator(orderNos.Length == 0 ? new[] { OrderNo } : orderNos),
            _unitOfWork,
            _dispatcher,
            new FixedTimeProvider(Now));

    private static CreateOrderCommand Command(params CreateOrderItem[] items)
        => new(
            UserId,
            MerchantId,
            new CreateOrderDelivery("张三", "13800138000", "上海市浦东新区 1 号"),
            Note: null,
            Currency: null,
            items.Length == 0 ? new[] { Item() } : items);

    private static CreateOrderItem Item(decimal unitPrice = 12.50m, int quantity = 2, Guid? merchantId = null)
        => new(merchantId ?? MerchantId, Guid.NewGuid(), "宫保鸡丁", unitPrice, quantity);

    [Fact]
    public async Task Handle_WithValidCommand_ReturnsCalculatedResultAndOrchestrates()
    {
        var result = await CreateHandler().Handle(Command(), CancellationToken.None);

        result.OrderNo.ShouldBe(OrderNo);
        result.Status.ShouldBe("PENDING_PAYMENT");
        result.ItemsTotal.ShouldBe(25.00m);
        result.DiscountTotal.ShouldBe(0.00m);
        result.TotalAmount.ShouldBe(29.00m);
        result.Currency.ShouldBe("CNY");

        _orders.AddCount.ShouldBe(1);
        _unitOfWork.SaveCount.ShouldBe(1);
        _dispatcher.Dispatched.ShouldNotBeNull().Count.ShouldBe(1);
        _orders.Orders.Values.Single().DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenFirstOrderNoTaken_UsesNextCandidate()
    {
        var first = "20261201043000000001";
        var second = "20261201043000000002";
        _orders.ExistingOrderNos.Add(first);

        var result = await CreateHandler(first, second).Handle(Command(), CancellationToken.None);

        result.OrderNo.ShouldBe(second);
    }

    [Fact]
    public async Task Handle_WhenAllOrderNosTaken_ThrowsDomainException()
    {
        var candidates = new[]
        {
            "20261201043000000001",
            "20261201043000000002",
            "20261201043000000003"
        };
        foreach (var candidate in candidates)
        {
            _orders.ExistingOrderNos.Add(candidate);
        }

        await Should.ThrowAsync<DomainException>(async () =>
            await CreateHandler(candidates).Handle(Command(), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_WithItemsFromMultipleMerchants_ThrowsDomainException()
    {
        await Should.ThrowAsync<DomainException>(async () =>
            await CreateHandler().Handle(
                Command(Item(), Item(merchantId: Guid.NewGuid())),
                CancellationToken.None));
    }

    [Fact]
    public async Task Handle_WithUnsupportedCurrency_ThrowsDomainException()
    {
        var command = Command() with { Currency = "USD" };

        await Should.ThrowAsync<DomainException>(async () =>
            await CreateHandler().Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_WithoutCurrency_DefaultsToCny()
    {
        var result = await CreateHandler().Handle(Command(), CancellationToken.None);

        result.Currency.ShouldBe("CNY");
    }
}
