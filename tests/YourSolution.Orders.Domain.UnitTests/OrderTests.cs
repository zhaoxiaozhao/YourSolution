using Shouldly;
using YourSolution.BuildingBlocks.Domain;
using YourSolution.Orders.Domain.Orders;
using YourSolution.Orders.Domain.Orders.Events;

namespace YourSolution.Orders.Domain.UnitTests;

public sealed class OrderTests
{
    [Fact]
    public void Create_WithValidLines_CalculatesTotalAndRaisesCreatedEvent()
    {
        var order = Order.Create(
            "张三",
            "cny",
            [
                new OrderLineDraft("键盘", 199.50m, 2),
                new OrderLineDraft("鼠标", 99.90m, 1)
            ]);

        order.Total.Amount.ShouldBe(498.90m);
        order.Total.Currency.ShouldBe("CNY");
        order.Status.ShouldBe(OrderStatus.Pending);
        order.Lines.Count.ShouldBe(2);
        order.DomainEvents.Count.ShouldBe(1);
        order.DomainEvents.Single().ShouldBeOfType<OrderCreatedDomainEvent>();
    }

    [Fact]
    public void Create_WithoutLines_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => Order.Create("张三", "CNY", []))
            .Message.ShouldContain("至少需要一条明细");
    }

    [Fact]
    public void Create_WithBlankCustomerName_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() =>
            Order.Create("  ", "CNY", [new OrderLineDraft("键盘", 10m, 1)]));
    }

    [Fact]
    public void Create_WithNonPositiveQuantity_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() =>
            Order.Create("张三", "CNY", [new OrderLineDraft("键盘", 10m, 0)]));
    }

    [Fact]
    public void Submit_ChangesStatusAndRaisesSubmittedEvent()
    {
        var order = Order.Create("张三", "CNY", [new OrderLineDraft("键盘", 10m, 1)]);
        order.ClearDomainEvents();

        order.Submit();

        order.Status.ShouldBe(OrderStatus.Submitted);
        order.DomainEvents.Single().ShouldBeOfType<OrderSubmittedDomainEvent>();
    }

    [Fact]
    public void Submit_Twice_ThrowsDomainException()
    {
        var order = Order.Create("张三", "CNY", [new OrderLineDraft("键盘", 10m, 1)]);
        order.Submit();

        Should.Throw<DomainException>(order.Submit)
            .Message.ShouldContain("仅待提交订单可以提交");
    }
}
