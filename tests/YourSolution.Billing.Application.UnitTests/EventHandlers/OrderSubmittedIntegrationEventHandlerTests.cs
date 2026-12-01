using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using YourSolution.Billing.Application.EventHandlers;
using YourSolution.Billing.Application.Exceptions;
using YourSolution.Billing.Application.UnitTests.Fakes;
using YourSolution.Orders.Contracts;

namespace YourSolution.Billing.Application.UnitTests.EventHandlers;

public sealed class OrderSubmittedIntegrationEventHandlerTests
{
    private readonly FakeInvoiceRepository _repository = new();
    private readonly FakeInvoiceUnitOfWork _unitOfWork = new();

    private OrderSubmittedIntegrationEventHandler CreateHandler()
        => new(_repository, _unitOfWork, NullLogger<OrderSubmittedIntegrationEventHandler>.Instance);

    [Fact]
    public async Task Handle_WithNewOrder_IssuesInvoice()
    {
        var orderId = Guid.NewGuid();

        await CreateHandler().HandleAsync(
            new OrderSubmittedIntegrationEvent(orderId, "张三", 199.50m, "CNY", DateTimeOffset.UtcNow),
            CancellationToken.None);

        _repository.Invoices.Values.ShouldHaveSingleItem().OrderId.ShouldBe(orderId);
        _unitOfWork.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task Handle_WithDuplicateEvent_IsIdempotent()
    {
        var orderId = Guid.NewGuid();
        var integrationEvent = new OrderSubmittedIntegrationEvent(orderId, "张三", 100m, "CNY", DateTimeOffset.UtcNow);
        var handler = CreateHandler();

        await handler.HandleAsync(integrationEvent, CancellationToken.None);
        await handler.HandleAsync(integrationEvent, CancellationToken.None);

        _repository.Invoices.Count.ShouldBe(1);
        _unitOfWork.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task Handle_WhenUniqueKeyViolation_AcksAsIdempotent()
    {
        var orderId = Guid.NewGuid();
        _unitOfWork.SaveException = new DuplicateInvoiceException(orderId);

        await Should.NotThrowAsync(() => CreateHandler().HandleAsync(
            new OrderSubmittedIntegrationEvent(orderId, "张三", 100m, "CNY", DateTimeOffset.UtcNow),
            CancellationToken.None));

        _unitOfWork.SaveCount.ShouldBe(1);
    }
}
