using FluentValidation;

namespace YourSolution.FoodOrdering.Application.Orders.Queries.GetOrder;

public sealed class GetOrderQueryValidator : AbstractValidator<GetOrderQuery>
{
    public GetOrderQueryValidator()
    {
        RuleFor(query => query.OrderId)
            .NotEmpty().WithMessage("订单标识不能为空。");

        RuleFor(query => query.UserId)
            .NotEmpty().WithMessage("用户标识不能为空。");
    }
}
