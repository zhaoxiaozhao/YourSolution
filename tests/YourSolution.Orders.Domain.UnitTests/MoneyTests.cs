using Shouldly;
using YourSolution.BuildingBlocks.Domain;
using YourSolution.Orders.Domain.Orders;

namespace YourSolution.Orders.Domain.UnitTests;

public sealed class MoneyTests
{
    [Fact]
    public void Add_SameCurrency_ReturnsSum()
    {
        var result = new Money(10.10m, "cny") + new Money(5.05m, "CNY");

        result.Amount.ShouldBe(15.15m);
        result.Currency.ShouldBe("CNY");
    }

    [Fact]
    public void Constructor_RoundsToTwoDecimalsUsingBankersRounding()
    {
        new Money(10.005m, "CNY").Amount.ShouldBe(10.00m);
        new Money(10.015m, "CNY").Amount.ShouldBe(10.02m);
    }

    [Fact]
    public void Add_DifferentCurrency_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => new Money(10m, "CNY") + new Money(5m, "USD"));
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
    public void Equality_IsBasedOnAllComponents()
    {
        new Money(9.99m, "CNY").ShouldBe(new Money(9.99m, "cny"));
        new Money(9.99m, "CNY").ShouldNotBe(new Money(9.99m, "USD"));
    }
}
