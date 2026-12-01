using Shouldly;
using YourSolution.BuildingBlocks.Domain;
using YourSolution.FoodOrdering.Domain.Orders;
using YourSolution.FoodOrdering.Domain.Orders.Events;

namespace YourSolution.FoodOrdering.Domain.UnitTests;

public sealed class OrderTests
{
    private static readonly Guid MerchantId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private const string ValidOrderNo = "20261201043000123456";

    private static DeliveryInfo Delivery => new("张三", "13800138000", "上海市浦东新区 1 号");

    private static OrderItemDraft Draft(decimal unitPrice = 12.50m, int quantity = 2, Guid? merchantId = null)
        => new(merchantId ?? MerchantId, Guid.NewGuid(), "宫保鸡丁", unitPrice, quantity);

    private static Order Create(params OrderItemDraft[] items)
        => Order.Create(
            UserId,
            MerchantId,
            Delivery,
            note: null,
            currency: "CNY",
            items,
            ValidOrderNo,
            DateTimeOffset.UtcNow);

    [Fact]
    public void Create_WithValidItems_CalculatesTotalWithFixedFees()
    {
        var order = Create(Draft(12.50m, 2));

        order.ItemsTotal.Amount.ShouldBe(25.00m);
        order.PackingFee.Amount.ShouldBe(1.00m);
        order.DeliveryFee.Amount.ShouldBe(3.00m);
        order.DiscountTotal.Amount.ShouldBe(0.00m);
        order.TotalAmount.Amount.ShouldBe(29.00m);
        order.TotalAmount.Currency.ShouldBe("CNY");
        order.Status.ShouldBe(OrderStatus.PendingPayment);
        order.Status.ToCode().ShouldBe("PENDING_PAYMENT");
        order.Items.Count.ShouldBe(1);
        order.CreatedAt.ShouldNotBe(default);
    }

    [Fact]
    public void Create_WithValidOrder_RaisesOrderCreatedEvent()
    {
        var order = Create(Draft());

        order.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<OrderCreatedDomainEvent>();
        var created = (OrderCreatedDomainEvent)order.DomainEvents.Single();
        created.OrderNo.ShouldBe(ValidOrderNo);
        created.TotalAmount.ShouldBe(29.00m);
    }

    [Fact]
    public void Create_WithoutItems_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => Create())
            .Message.ShouldContain("至少需要一条餐品");
    }

    [Fact]
    public void Create_WithEmptyUserId_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => Order.Create(
                Guid.Empty, MerchantId, Delivery, null, "CNY", [Draft()], ValidOrderNo, DateTimeOffset.UtcNow))
            .Message.ShouldContain("用户标识");
    }

    [Fact]
    public void Create_WithEmptyMerchantId_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => Order.Create(
                UserId, Guid.Empty, Delivery, null, "CNY", [Draft()], ValidOrderNo, DateTimeOffset.UtcNow))
            .Message.ShouldContain("商家标识");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.01)]
    public void Create_WithNonPositiveUnitPrice_ThrowsDomainException(decimal unitPrice)
    {
        Should.Throw<DomainException>(() => Create(Draft(unitPrice, 1)))
            .Message.ShouldContain("单价必须大于 0");
    }

    [Fact]
    public void Create_WithNonPositiveQuantity_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => Create(Draft(10m, 0)))
            .Message.ShouldContain("数量必须大于 0");
    }

    [Fact]
    public void Create_WithItemsFromMultipleMerchants_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => Create(Draft(), Draft(merchantId: Guid.NewGuid())))
            .Message.ShouldContain("只能包含一个商家");
    }

    [Fact]
    public void Create_WithNoteOver200Characters_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => Order.Create(
                UserId, MerchantId, Delivery, new string('备', 201), "CNY", [Draft()], ValidOrderNo, DateTimeOffset.UtcNow))
            .Message.ShouldContain("备注长度");
    }

    [Fact]
    public void Create_WithBlankNote_StoresNull()
    {
        var order = Order.Create(
            UserId, MerchantId, Delivery, "   ", "CNY", [Draft()], ValidOrderNo, DateTimeOffset.UtcNow);

        order.Note.ShouldBeNull();
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("EUR")]
    public void Create_WithUnsupportedCurrency_ThrowsDomainException(string currency)
    {
        Should.Throw<DomainException>(() => Order.Create(
                UserId, MerchantId, Delivery, null, currency, [Draft()], ValidOrderNo, DateTimeOffset.UtcNow))
            .Message.ShouldContain("仅支持人民币");
    }

    [Fact]
    public void Create_WithoutCurrency_DefaultsToCny()
    {
        var order = Order.Create(
            UserId, MerchantId, Delivery, null, null, [Draft()], ValidOrderNo, DateTimeOffset.UtcNow);

        order.Currency.ShouldBe("CNY");
    }

    [Fact]
    public void Create_WithInvalidOrderNo_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => Order.Create(
                UserId, MerchantId, Delivery, null, "CNY", [Draft()], "123", DateTimeOffset.UtcNow))
            .Message.ShouldContain("订单号");
    }

    [Fact]
    public void ApplyDiscounts_WithinPayable_ReducesTotal()
    {
        var order = Create(Draft(12.50m, 2));

        order.ApplyDiscounts([new OrderDiscount("NEW_USER", "新客立减", new Money(5m, "CNY"))]);

        order.DiscountTotalAmount.ShouldBe(5m);
        order.TotalAmount.Amount.ShouldBe(24.00m);
        order.Discounts.ShouldHaveSingleItem().Code.ShouldBe("NEW_USER");
    }

    [Fact]
    public void ApplyDiscounts_ExceedingPayable_ThrowsDomainException()
    {
        var order = Create(Draft(12.50m, 2));

        Should.Throw<DomainException>(() =>
                order.ApplyDiscounts([new OrderDiscount("OVER", "超额", new Money(30m, "CNY"))]))
            .Message.ShouldContain("折扣金额不能超过");
    }

    [Fact]
    public void ApplyDiscounts_WithDifferentCurrency_ThrowsDomainException()
    {
        var order = Create(Draft());

        Should.Throw<DomainException>(() =>
            order.ApplyDiscounts([new OrderDiscount("USD", "外币", new Money(1m, "USD"))]));
    }
}
