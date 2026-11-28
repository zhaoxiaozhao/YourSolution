namespace YourSolution.Billing.Contracts;

/// <summary>发票对外查询契约，其他模块与外部调用方只依赖此类型。</summary>
public sealed record InvoiceSummary(
    Guid Id,
    Guid OrderId,
    string CustomerName,
    string Status,
    decimal Amount,
    string Currency,
    DateTimeOffset IssuedAt,
    DateTimeOffset? VoidedAt);
