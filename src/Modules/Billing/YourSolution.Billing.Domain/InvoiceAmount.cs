using YourSolution.BuildingBlocks.Domain;

namespace YourSolution.Billing.Domain;

public enum InvoiceStatus
{
    Issued = 0,
    Voided = 1
}

/// <summary>发票金额值对象：独立于 Orders 的同名概念，模块之间不共享业务类型。</summary>
public sealed class InvoiceAmount : ValueObject
{
    public decimal Amount { get; }

    public string Currency { get; }

    public InvoiceAmount(decimal amount, string currency)
    {
        if (amount < 0)
        {
            throw new DomainException("发票金额不能为负数。");
        }

        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3)
        {
            throw new DomainException("币种必须是三位字母代码。");
        }

        Amount = decimal.Round(amount, 2, MidpointRounding.ToEven);
        Currency = currency.Trim().ToUpperInvariant();
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }
}
