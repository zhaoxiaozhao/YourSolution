using YourSolution.BuildingBlocks.Domain;

namespace YourSolution.FoodOrdering.Domain.Orders;

/// <summary>
/// 订单折扣：为后续活动/优惠券预留的聚合内值对象。
/// 本期订单不会产生折扣，仅用于固定公式与不变式（I9）。
/// </summary>
public sealed class OrderDiscount : ValueObject
{
    public string Code { get; }

    public string Description { get; }

    public Money Amount { get; }

    public OrderDiscount(string code, string description, Money amount)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("折扣标识不能为空。");
        }

        var normalizedCode = code.Trim();
        if (normalizedCode.Length > 50)
        {
            throw new DomainException("折扣标识长度不能超过 50。");
        }

        var normalizedDescription = (description ?? string.Empty).Trim();
        if (normalizedDescription.Length > 200)
        {
            throw new DomainException("折扣描述长度不能超过 200。");
        }

        Code = normalizedCode;
        Description = normalizedDescription;
        Amount = amount;
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Code;
        yield return Description;
        yield return Amount;
    }
}
