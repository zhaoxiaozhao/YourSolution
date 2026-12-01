using FluentValidation;

namespace YourSolution.FoodOrdering.Application.Orders.Commands.CreateOrder;

public sealed class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(command => command.UserId)
            .NotEmpty().WithMessage("用户标识不能为空。");

        RuleFor(command => command.MerchantId)
            .NotEmpty().WithMessage("商家标识不能为空。");

        RuleFor(command => command.Currency)
            .Must(currency => string.IsNullOrWhiteSpace(currency)
                              || string.Equals(currency.Trim(), "CNY", StringComparison.OrdinalIgnoreCase))
            .WithMessage("当前仅支持人民币（CNY）。");

        RuleFor(command => command.Note)
            .MaximumLength(200).WithMessage("备注长度不能超过 200 个字符。");

        RuleFor(command => command.Delivery)
            .NotNull().WithMessage("配送信息不能为空。");

        RuleFor(command => command.Delivery.ReceiverName)
            .NotEmpty().WithMessage("收货人姓名不能为空。")
            .MaximumLength(50).WithMessage("收货人姓名长度不能超过 50。");

        RuleFor(command => command.Delivery.Phone)
            .NotEmpty().WithMessage("手机号不能为空。")
            .Matches("^1[3-9]\\d{9}$").WithMessage("手机号格式不正确。");

        RuleFor(command => command.Delivery.Address)
            .NotEmpty().WithMessage("收货地址不能为空。")
            .MaximumLength(200).WithMessage("收货地址长度不能超过 200。");

        RuleFor(command => command.Items)
            .NotEmpty().WithMessage("订单至少需要一条餐品。");

        RuleForEach(command => command.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.MerchantId)
                .NotEmpty().WithMessage("餐品商家标识不能为空。");

            item.RuleFor(i => i.ProductId)
                .NotEmpty().WithMessage("餐品标识不能为空。");

            item.RuleFor(i => i.ProductName)
                .NotEmpty().WithMessage("餐品名称不能为空。")
                .MaximumLength(100).WithMessage("餐品名称长度不能超过 100。");

            item.RuleFor(i => i.UnitPrice)
                .GreaterThan(0).WithMessage("餐品单价必须大于 0。");

            item.RuleFor(i => i.Quantity)
                .GreaterThan(0).WithMessage("餐品数量必须大于 0。");
        });
    }
}
