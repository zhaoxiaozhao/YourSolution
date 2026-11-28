using System.Text.Json;
using Shouldly;
using YourSolution.Orders.Contracts;

namespace YourSolution.Orders.Application.UnitTests.Contracts;

/// <summary>
/// 集成事件契约快照：锁定跨服务载荷的字段名与 routing key。
/// 破坏性变更（重命名/删除字段、改 TypeName）会让消费端反序列化或队列绑定失效。
/// </summary>
public sealed class OrderSubmittedIntegrationEventContractTests
{
    [Fact]
    public void OrderSubmittedIntegrationEvent_ShouldKeep_BackwardCompatibleContract()
    {
        var orderId = Guid.NewGuid();
        var submittedAt = DateTimeOffset.UtcNow;

        // 与 OutboxWriter 及消费者保持一致：使用 System.Text.Json 默认选项。
        var json = JsonSerializer.Serialize(new OrderSubmittedIntegrationEvent(
            orderId, "契约客户", 321.50m, "CNY", submittedAt));

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        root.TryGetProperty("OrderId", out var orderIdProperty).ShouldBeTrue("缺少字段 OrderId");
        orderIdProperty.GetGuid().ShouldBe(orderId);

        root.TryGetProperty("CustomerName", out var customerProperty).ShouldBeTrue("缺少字段 CustomerName");
        customerProperty.GetString().ShouldBe("契约客户");

        root.TryGetProperty("TotalAmount", out var amountProperty).ShouldBeTrue("缺少字段 TotalAmount");
        amountProperty.GetDecimal().ShouldBe(321.50m);

        root.TryGetProperty("Currency", out var currencyProperty).ShouldBeTrue("缺少字段 Currency");
        currencyProperty.GetString().ShouldBe("CNY");

        root.TryGetProperty("SubmittedAt", out var submittedProperty).ShouldBeTrue("缺少字段 SubmittedAt");
        submittedProperty.GetDateTimeOffset().ShouldBe(submittedAt);

        // 事件信封字段必须存在；EventType 只用于路由，不应写入载荷。
        root.TryGetProperty("MessageId", out _).ShouldBeTrue("缺少字段 MessageId");
        root.TryGetProperty("OccurredAt", out _).ShouldBeTrue("缺少字段 OccurredAt");
        root.TryGetProperty("EventType", out _).ShouldBeFalse("EventType 不应被序列化到载荷");

        // routing key 稳定性：改动会破坏现有队列绑定。
        OrderSubmittedIntegrationEvent.TypeName.ShouldBe("orders.order-submitted");

        // 消费端路径：往返反序列化。
        var roundTrip = JsonSerializer.Deserialize<OrderSubmittedIntegrationEvent>(json).ShouldNotBeNull();
        roundTrip.OrderId.ShouldBe(orderId);
        roundTrip.CustomerName.ShouldBe("契约客户");
        roundTrip.TotalAmount.ShouldBe(321.50m);
        roundTrip.Currency.ShouldBe("CNY");
        roundTrip.SubmittedAt.ShouldBe(submittedAt);
    }
}
