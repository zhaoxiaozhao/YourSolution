using Shouldly;
using YourSolution.Orders.Infrastructure.Persistence.Outbox;

namespace YourSolution.Orders.Api.FunctionalTests;

/// <summary>Outbox 记录必须保留入队时的 W3C trace 上下文，投递时才能续接原始链路。</summary>
public sealed class OutboxTraceContextTests
{
    private const string TraceParent = "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01";

    [Fact]
    public void Create_WithTraceContext_PreservesValues()
    {
        var message = OutboxMessage.Create(
            "orders.order-submitted",
            "{}",
            DateTimeOffset.UtcNow,
            TraceParent,
            "vendor=test");

        message.TraceParent.ShouldBe(TraceParent);
        message.TraceState.ShouldBe("vendor=test");
    }

    [Fact]
    public void Create_WithoutTraceContext_LeavesNull()
    {
        var message = OutboxMessage.Create(
            "orders.order-submitted",
            "{}",
            DateTimeOffset.UtcNow);

        message.TraceParent.ShouldBeNull();
        message.TraceState.ShouldBeNull();
    }
}
