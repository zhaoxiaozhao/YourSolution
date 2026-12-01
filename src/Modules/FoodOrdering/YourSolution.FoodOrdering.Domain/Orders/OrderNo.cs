using System.Text.RegularExpressions;
using YourSolution.BuildingBlocks.Domain;

namespace YourSolution.FoodOrdering.Domain.Orders;

/// <summary>订单号值对象：yyyyMMddHHmmss（UTC）+ 6 位随机数，共 20 位数字。</summary>
public sealed class OrderNo : ValueObject
{
    private static readonly Regex Pattern = new("^\\d{20}$", RegexOptions.Compiled);

    public string Value { get; }

    private OrderNo(string value) => Value = value;

    public static OrderNo From(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || !Pattern.IsMatch(value.Trim()))
        {
            throw new DomainException("订单号必须是 20 位数字（yyyyMMddHHmmss + 6 位随机数）。");
        }

        return new OrderNo(value.Trim());
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
