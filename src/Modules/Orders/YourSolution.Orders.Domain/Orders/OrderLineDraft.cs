namespace YourSolution.Orders.Domain.Orders;

/// <summary>创建订单时的明细草稿，用于把外部输入与领域实体隔离。</summary>
public sealed record OrderLineDraft(string ProductName, decimal UnitPrice, int Quantity);
