using Shouldly;
using YourSolution.BuildingBlocks.Domain;
using YourSolution.FoodOrdering.Domain.Orders;

namespace YourSolution.FoodOrdering.Domain.UnitTests;

public sealed class DeliveryInfoTests
{
    [Fact]
    public void Constructor_WithValidValues_TrimsFields()
    {
        var delivery = new DeliveryInfo("  张三 ", " 13800138000 ", " 上海市浦东新区 1 号 ");

        delivery.ReceiverName.ShouldBe("张三");
        delivery.Phone.ShouldBe("13800138000");
        delivery.Address.ShouldBe("上海市浦东新区 1 号");
    }

    [Fact]
    public void Constructor_WithBlankName_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => new DeliveryInfo(" ", "13800138000", "上海市"));
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("23800138000")]
    [InlineData("1380013800")]
    [InlineData("138001380001")]
    public void Constructor_WithInvalidPhone_ThrowsDomainException(string phone)
    {
        Should.Throw<DomainException>(() => new DeliveryInfo("张三", phone, "上海市"));
    }

    [Fact]
    public void Constructor_WithTooLongAddress_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => new DeliveryInfo("张三", "13800138000", new string('地', 201)));
    }
}
