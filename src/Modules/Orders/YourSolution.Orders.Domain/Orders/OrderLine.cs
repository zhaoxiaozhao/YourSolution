using YourSolution.BuildingBlocks.Domain;

namespace YourSolution.Orders.Domain.Orders;

/// <summary>订单明细：聚合内部实体，只能经聚合根创建与修改。</summary>
public sealed class OrderLine : Entity<Guid>
{
    public string ProductName { get; private set; } = string.Empty;

    public Money UnitPrice { get; private set; } = null!;

    public int Quantity { get; private set; }

    public Money LineTotal => UnitPrice * Quantity;

    private OrderLine()
    {
        // EF Core 物化需要
    }

    internal OrderLine(string productName, Money unitPrice, int quantity)
    {
        if (string.IsNullOrWhiteSpace(productName))
        {
            throw new DomainException("商品名称不能为空。");
        }

        if (quantity <= 0)
        {
            throw new DomainException("商品数量必须大于 0。");
        }

        Id = Guid.NewGuid();
        ProductName = productName.Trim();
        UnitPrice = unitPrice;
        Quantity = quantity;
    }
}
