using YourSolution.BuildingBlocks.Domain;

namespace YourSolution.FoodOrdering.Domain.Orders;

/// <summary>订单餐品：聚合内部实体，保存下单时的餐品快照。</summary>
public sealed class OrderItem : Entity<Guid>
{
    public Guid MerchantId { get; private set; }

    public Guid ProductId { get; private set; }

    public string ProductName { get; private set; } = string.Empty;

    public Money UnitPrice { get; private set; } = null!;

    public int Quantity { get; private set; }

    public Money LineTotal => UnitPrice * Quantity;

    private OrderItem()
    {
        // EF Core 物化需要
    }

    internal OrderItem(OrderItemDraft draft, Guid merchantId, string currency)
    {
        if (draft.MerchantId != merchantId)
        {
            throw new DomainException("一个订单只能包含一个商家的餐品。");
        }

        if (draft.ProductId == Guid.Empty)
        {
            throw new DomainException("餐品标识不能为空。");
        }

        if (string.IsNullOrWhiteSpace(draft.ProductName))
        {
            throw new DomainException("餐品名称不能为空。");
        }

        var normalizedName = draft.ProductName.Trim();
        if (normalizedName.Length > 100)
        {
            throw new DomainException("餐品名称长度不能超过 100。");
        }

        if (draft.UnitPrice <= 0)
        {
            throw new DomainException("餐品单价必须大于 0。");
        }

        if (draft.Quantity <= 0)
        {
            throw new DomainException("餐品数量必须大于 0。");
        }

        Id = Guid.NewGuid();
        MerchantId = merchantId;
        ProductId = draft.ProductId;
        ProductName = normalizedName;
        UnitPrice = new Money(draft.UnitPrice, currency);
        Quantity = draft.Quantity;
    }
}
