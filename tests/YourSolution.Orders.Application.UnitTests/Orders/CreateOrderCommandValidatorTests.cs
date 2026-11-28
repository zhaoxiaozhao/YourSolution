using Shouldly;
using YourSolution.Orders.Application.Orders.Commands.CreateOrder;

namespace YourSolution.Orders.Application.UnitTests.Orders;

public sealed class CreateOrderCommandValidatorTests
{
    private readonly CreateOrderCommandValidator _validator = new();

    [Fact]
    public async Task Validate_WithValidCommand_IsValid()
    {
        var result = await _validator.ValidateAsync(
            new CreateOrderCommand("王五", "CNY", [new CreateOrderLine("键盘", 120m, 1)]));

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task Validate_WithEmptyCustomerAndNoLines_ReportsBothErrors()
    {
        var result = await _validator.ValidateAsync(
            new CreateOrderCommand("", "CNY", []));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(failure => failure.PropertyName == nameof(CreateOrderCommand.CustomerName));
        result.Errors.ShouldContain(failure => failure.PropertyName == nameof(CreateOrderCommand.Lines));
    }

    [Fact]
    public async Task Validate_WithNonPositivePrice_ReportsUnitPriceError()
    {
        var result = await _validator.ValidateAsync(
            new CreateOrderCommand("王五", "CNY", [new CreateOrderLine("键盘", 0m, 1)]));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(failure => failure.PropertyName.EndsWith("UnitPrice", StringComparison.Ordinal));
    }
}
