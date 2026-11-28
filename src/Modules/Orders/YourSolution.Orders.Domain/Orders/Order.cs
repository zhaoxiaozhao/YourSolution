using YourSolution.BuildingBlocks.Domain;
using YourSolution.Orders.Domain.Orders.Events;

namespace YourSolution.Orders.Domain.Orders;

/// <summary>
/// 订单聚合根。所有状态变更必须经过聚合方法，以保证不变式。
/// </summary>
public sealed class Order : AggregateRoot<Guid>
{
    private readonly List<OrderLine> _lines = [];

    public string CustomerName { get; private set; } = string.Empty;

    public string Currency { get; private set; } = string.Empty;

    public OrderStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyCollection<OrderLine> Lines => _lines.AsReadOnly();

    public Money Total
    {
        get
        {
            var total = Money.Zero(Currency);
            foreach (var line in _lines)
            {
                total += line.LineTotal;
            }

            return total;
        }
    }

    private Order()
    {
        // EF Core 物化需要
    }

    public static Order Create(
        string customerName,
        string currency,
        IReadOnlyCollection<OrderLineDraft> lines)
    {
        if (string.IsNullOrWhiteSpace(customerName))
        {
            throw new DomainException("客户名称不能为空。");
        }

        if (lines is null || lines.Count == 0)
        {
            throw new DomainException("订单至少需要一条明细。");
        }

        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerName = customerName.Trim(),
            Currency = currency.Trim().ToUpperInvariant(),
            Status = OrderStatus.Pending,
            CreatedAt = DateTimeOffset.UtcNow
        };

        foreach (var line in lines)
        {
            order._lines.Add(new OrderLine(line.ProductName, new Money(line.UnitPrice, order.Currency), line.Quantity));
        }

        order.RaiseDomainEvent(new OrderCreatedDomainEvent(order.Id, order.CustomerName, order.Total.Amount, order.Currency));

        return order;
    }

    public void Submit()
    {
        if (Status != OrderStatus.Pending)
        {
            throw new DomainException($"仅待提交订单可以提交，当前状态为 {Status}。");
        }

        Status = OrderStatus.Submitted;
        RaiseDomainEvent(new OrderSubmittedDomainEvent(Id, Total.Amount, Currency));
    }
}
