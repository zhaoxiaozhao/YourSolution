using Shouldly;
using YourSolution.BuildingBlocks.Domain;
using YourSolution.FoodOrdering.Domain.Orders;

namespace YourSolution.FoodOrdering.Domain.UnitTests;

public sealed class MoneyTests
{
    [Fact]
    public void Constructor_WithHalfCent_RoundsAwayFromZero()
    {
        var money = new Money(0.335m, "cny");

        money.Amount.ShouldBe(0.34m);
        money.Currency.ShouldBe("CNY");
    }

    [Fact]
    public void Constructor_WithNegativeAmount_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => new Money(-0.01m, "CNY"));
    }

    [Fact]
    public void Constructor_WithInvalidCurrency_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => new Money(1m, "RMB1"));
    }

    [Fact]
    public void Operators_WithSameCurrency_Calculate()
    {
        var total = new Money(12.50m, "CNY") * 2 + new Money(1.00m, "CNY") - new Money(3.00m, "CNY");

        total.Amount.ShouldBe(23.00m);
    }
}
