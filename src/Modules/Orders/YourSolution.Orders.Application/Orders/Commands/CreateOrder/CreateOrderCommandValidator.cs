using FluentValidation;

namespace YourSolution.Orders.Application.Orders.Commands.CreateOrder;

public sealed class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(command => command.CustomerName)
            .NotEmpty().WithMessage("客户名称不能为空。")
            .MaximumLength(200).WithMessage("客户名称长度不能超过 200。");

        RuleFor(command => command.Currency)
            .NotEmpty().WithMessage("币种不能为空。")
            .Length(3).WithMessage("币种必须是三位字母代码。");

        RuleFor(command => command.Lines)
            .NotEmpty().WithMessage("订单至少需要一条明细。");

        RuleForEach(command => command.Lines).ChildRules(line =>
        {
            line.RuleFor(item => item.ProductName)
                .NotEmpty().WithMessage("商品名称不能为空。")
                .MaximumLength(200).WithMessage("商品名称长度不能超过 200。");

            line.RuleFor(item => item.UnitPrice)
                .GreaterThan(0).WithMessage("商品单价必须大于 0。");

            line.RuleFor(item => item.Quantity)
                .GreaterThan(0).WithMessage("商品数量必须大于 0。");
        });
    }
}
