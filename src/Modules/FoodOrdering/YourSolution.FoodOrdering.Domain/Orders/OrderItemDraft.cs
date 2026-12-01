namespace YourSolution.FoodOrdering.Domain.Orders;

/// <summary>创建订单时的餐品草稿，用于把外部输入与领域实体隔离。</summary>
public sealed record OrderItemDraft(
    Guid MerchantId,
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity);
