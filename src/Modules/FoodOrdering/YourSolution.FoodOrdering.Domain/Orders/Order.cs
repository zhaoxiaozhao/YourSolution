using YourSolution.BuildingBlocks.Domain;
using YourSolution.FoodOrdering.Domain.Orders.Events;

namespace YourSolution.FoodOrdering.Domain.Orders;

/// <summary>
/// 订餐订单聚合根。所有状态变更必须经过聚合方法，以保证不变式。
/// 本期只有「待支付」状态，支付/取消在后续上下文落地时再加。
/// </summary>
public sealed class Order : AggregateRoot<Guid>
{
    /// <summary>打包费固定 1.00 元。</summary>
    public const decimal PackingFeeValue = 1.00m;

    /// <summary>配送费固定 3.00 元。</summary>
    public const decimal DeliveryFeeValue = 3.00m;

    /// <summary>本期仅支持人民币。</summary>
    public const string DefaultCurrency = "CNY";

    private readonly List<OrderItem> _items = [];
    private readonly List<OrderDiscount> _discounts = [];

    public string OrderNo { get; private set; } = string.Empty;

    public Guid UserId { get; private set; }

    public Guid MerchantId { get; private set; }

    public OrderStatus Status { get; private set; }

    public string? Note { get; private set; }

    public DeliveryInfo Delivery { get; private set; } = null!;

    public string Currency { get; private set; } = DefaultCurrency;

    public decimal PackingFeeAmount { get; private set; } = PackingFeeValue;

    public decimal DeliveryFeeAmount { get; private set; } = DeliveryFeeValue;

    public decimal DiscountTotalAmount { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    public IReadOnlyCollection<OrderDiscount> Discounts => _discounts.AsReadOnly();

    public Money PackingFee => new(PackingFeeAmount, Currency);

    public Money DeliveryFee => new(DeliveryFeeAmount, Currency);

    public Money ItemsTotal
    {
        get
        {
            var total = Money.Zero(Currency);
            foreach (var item in _items)
            {
                total += item.LineTotal;
            }

            return total;
        }
    }

    public Money DiscountTotal => new(DiscountTotalAmount, Currency);

    /// <summary>订单最终金额 = 餐品总价 + 打包费 + 配送费 − 折扣。</summary>
    public Money TotalAmount => ItemsTotal + PackingFee + DeliveryFee - DiscountTotal;

    private Order()
    {
        // EF Core 物化需要
    }

    public static Order Create(
        Guid userId,
        Guid merchantId,
        DeliveryInfo delivery,
        string? note,
        string? currency,
        IReadOnlyCollection<OrderItemDraft> items,
        string orderNo,
        DateTimeOffset createdAt)
    {
        if (userId == Guid.Empty)
        {
            throw new DomainException("用户标识不能为空。");
        }

        if (merchantId == Guid.Empty)
        {
            throw new DomainException("商家标识不能为空。");
        }

        if (delivery is null)
        {
            throw new DomainException("配送信息不能为空。");
        }

        if (items is null || items.Count == 0)
        {
            throw new DomainException("订单至少需要一条餐品。");
        }

        var normalizedCurrency = string.IsNullOrWhiteSpace(currency)
            ? DefaultCurrency
            : currency.Trim().ToUpperInvariant();

        if (!string.Equals(normalizedCurrency, DefaultCurrency, StringComparison.Ordinal))
        {
            throw new DomainException("当前仅支持人民币（CNY）。");
        }

        var normalizedNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (normalizedNote is { Length: > 200 })
        {
            throw new DomainException("备注长度不能超过 200 个字符。");
        }

        var order = new Order
        {
            Id = Guid.NewGuid(),
            OrderNo = Domain.Orders.OrderNo.From(orderNo).Value,
            UserId = userId,
            MerchantId = merchantId,
            Status = OrderStatus.PendingPayment,
            Note = normalizedNote,
            Delivery = delivery,
            Currency = normalizedCurrency,
            PackingFeeAmount = PackingFeeValue,
            DeliveryFeeAmount = DeliveryFeeValue,
            DiscountTotalAmount = 0m,
            CreatedAt = createdAt
        };

        foreach (var draft in items)
        {
            order._items.Add(new OrderItem(draft, merchantId, normalizedCurrency));
        }

        order.RaiseDomainEvent(new OrderCreatedDomainEvent(
            order.Id,
            order.OrderNo,
            order.UserId,
            order.MerchantId,
            order.TotalAmount.Amount,
            order.Currency));

        return order;
    }

    /// <summary>
    /// 应用折扣（后续活动/优惠券使用）。本期无调用方，仅固化不变式与总价公式。
    /// </summary>
    internal void ApplyDiscounts(IReadOnlyCollection<OrderDiscount> discounts)
    {
        ArgumentNullException.ThrowIfNull(discounts);

        var total = Money.Zero(Currency);
        foreach (var discount in discounts)
        {
            Money.EnsureSameCurrency(total, discount.Amount);
            total += discount.Amount;
        }

        var payable = ItemsTotal + PackingFee + DeliveryFee;
        if (total.Amount > payable.Amount)
        {
            throw new DomainException("折扣金额不能超过订单应付金额。");
        }

        _discounts.Clear();
        _discounts.AddRange(discounts);
        DiscountTotalAmount = total.Amount;
    }
}
