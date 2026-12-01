using System.Text.RegularExpressions;
using YourSolution.BuildingBlocks.Domain;

namespace YourSolution.FoodOrdering.Domain.Orders;

/// <summary>配送信息值对象：收货人、手机号、收货地址。</summary>
public sealed class DeliveryInfo : ValueObject
{
    private static readonly Regex PhonePattern = new("^1[3-9]\\d{9}$", RegexOptions.Compiled);

    public string ReceiverName { get; }

    public string Phone { get; }

    public string Address { get; }

    public DeliveryInfo(string receiverName, string phone, string address)
    {
        if (string.IsNullOrWhiteSpace(receiverName))
        {
            throw new DomainException("收货人姓名不能为空。");
        }

        var normalizedName = receiverName.Trim();
        if (normalizedName.Length > 50)
        {
            throw new DomainException("收货人姓名长度不能超过 50。");
        }

        if (string.IsNullOrWhiteSpace(phone) || !PhonePattern.IsMatch(phone.Trim()))
        {
            throw new DomainException("手机号格式不正确。");
        }

        if (string.IsNullOrWhiteSpace(address))
        {
            throw new DomainException("收货地址不能为空。");
        }

        var normalizedAddress = address.Trim();
        if (normalizedAddress.Length > 200)
        {
            throw new DomainException("收货地址长度不能超过 200。");
        }

        ReceiverName = normalizedName;
        Phone = phone.Trim();
        Address = normalizedAddress;
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return ReceiverName;
        yield return Phone;
        yield return Address;
    }
}
