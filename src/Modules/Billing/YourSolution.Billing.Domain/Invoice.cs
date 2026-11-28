using YourSolution.BuildingBlocks.Domain;

namespace YourSolution.Billing.Domain;

/// <summary>发票聚合根：由订单提交事件驱动创建，拥有“已开具 → 已作废”状态机。</summary>
public sealed class Invoice : AggregateRoot<Guid>
{
    public Guid OrderId { get; private set; }

    public string CustomerName { get; private set; } = string.Empty;

    public InvoiceAmount Amount { get; private set; } = null!;

    public InvoiceStatus Status { get; private set; }

    public DateTimeOffset IssuedAt { get; private set; }

    public DateTimeOffset? VoidedAt { get; private set; }

    private Invoice()
    {
        // EF Core 物化需要
    }

    public static Invoice Issue(Guid orderId, string customerName, decimal amount, string currency)
    {
        if (orderId == Guid.Empty)
        {
            throw new DomainException("订单标识不能为空。");
        }

        if (string.IsNullOrWhiteSpace(customerName))
        {
            throw new DomainException("客户名称不能为空。");
        }

        return new Invoice
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            CustomerName = customerName.Trim(),
            Amount = new InvoiceAmount(amount, currency),
            Status = InvoiceStatus.Issued,
            IssuedAt = DateTimeOffset.UtcNow
        };
    }

    public void Void()
    {
        if (Status == InvoiceStatus.Voided)
        {
            throw new DomainException("发票已作废，不能重复作废。");
        }

        Status = InvoiceStatus.Voided;
        VoidedAt = DateTimeOffset.UtcNow;
    }
}
