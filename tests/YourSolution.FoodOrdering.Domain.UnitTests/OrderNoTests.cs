using Shouldly;
using YourSolution.BuildingBlocks.Domain;
using YourSolution.FoodOrdering.Domain.Orders;

namespace YourSolution.FoodOrdering.Domain.UnitTests;

public sealed class OrderNoTests
{
    [Fact]
    public void From_WithTwentyDigits_ReturnsValue()
    {
        var orderNo = OrderNo.From("20261201043000123456");

        orderNo.Value.ShouldBe("20261201043000123456");
    }

    [Theory]
    [InlineData("")]
    [InlineData("2026120104300012345")]
    [InlineData("202612010430001234567")]
    [InlineData("2026120104300012345A")]
    public void From_WithInvalidFormat_ThrowsDomainException(string value)
    {
        Should.Throw<DomainException>(() => OrderNo.From(value));
    }
}
