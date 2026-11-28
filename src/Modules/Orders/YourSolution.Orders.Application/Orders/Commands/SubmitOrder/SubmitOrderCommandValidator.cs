using FluentValidation;

namespace YourSolution.Orders.Application.Orders.Commands.SubmitOrder;

public sealed class SubmitOrderCommandValidator : AbstractValidator<SubmitOrderCommand>
{
    public SubmitOrderCommandValidator()
    {
        RuleFor(command => command.OrderId)
            .NotEmpty().WithMessage("订单标识不能为空。");
    }
}
