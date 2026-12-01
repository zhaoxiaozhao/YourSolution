using Shouldly;
using YourSolution.FoodOrdering.Application.Orders.Commands.CreateOrder;

namespace YourSolution.FoodOrdering.Application.UnitTests.Orders;

public sealed class CreateOrderCommandValidatorTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid MerchantId = Guid.NewGuid();

    private static CreateOrderCommand Command(
        string? currency = null,
        string? note = null,
        decimal unitPrice = 12.50m,
        string phone = "13800138000",
        params CreateOrderItem[] items)
        => new(
            UserId,
            MerchantId,
            new CreateOrderDelivery("张三", phone, "上海市浦东新区 1 号"),
            note,
            currency,
            items.Length == 0 ? new[] { Item(unitPrice) } : items);

    private static CreateOrderItem Item(decimal unitPrice = 12.50m, int quantity = 2)
        => new(MerchantId, Guid.NewGuid(), "宫保鸡丁", unitPrice, quantity);

    [Fact]
    public void Validate_WithValidCommand_IsValid()
    {
        new CreateOrderCommandValidator().Validate(Command()).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Validate_WithoutCurrency_IsValid()
    {
        new CreateOrderCommandValidator().Validate(Command(currency: null)).IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("EUR")]
    public void Validate_WithUnsupportedCurrency_IsInvalid(string currency)
    {
        var result = new CreateOrderCommandValidator().Validate(Command(currency: currency));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(error => error.ErrorMessage.Contains("人民币"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_WithNonPositiveUnitPrice_IsInvalid(decimal unitPrice)
    {
        var result = new CreateOrderCommandValidator().Validate(Command(unitPrice: unitPrice));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(error => error.ErrorMessage.Contains("单价必须大于 0"));
    }

    [Fact]
    public void Validate_WithNoteOver200Characters_IsInvalid()
    {
        var result = new CreateOrderCommandValidator().Validate(Command(note: new string('备', 201)));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(error => error.ErrorMessage.Contains("备注长度"));
    }

    [Fact]
    public void Validate_WithoutItems_IsInvalid()
    {
        var command = Command() with { Items = [] };

        var result = new CreateOrderCommandValidator().Validate(command);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(error => error.ErrorMessage.Contains("至少需要一条餐品"));
    }

    [Fact]
    public void Validate_WithInvalidPhone_IsInvalid()
    {
        var result = new CreateOrderCommandValidator().Validate(Command(phone: "12345"));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(error => error.ErrorMessage.Contains("手机号格式"));
    }

    [Fact]
    public void Validate_WithEmptyUserId_IsInvalid()
    {
        var command = Command() with { UserId = Guid.Empty };

        var result = new CreateOrderCommandValidator().Validate(command);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(error => error.ErrorMessage.Contains("用户标识"));
    }
}
