namespace YourSolution.Billing.Application.Exceptions;

/// <summary>同一订单已存在发票（数据库唯一键兜底），用于把并发重复消息按幂等成功处理。</summary>
public sealed class DuplicateInvoiceException(Guid orderId)
    : Exception($"订单 '{orderId}' 已存在发票。")
{
    public Guid OrderId { get; } = orderId;
}
