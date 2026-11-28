using Shouldly;
using YourSolution.BuildingBlocks.Application.Exceptions;
using YourSolution.Orders.Application.Orders.Commands.SubmitOrder;
using YourSolution.Orders.Application.UnitTests.Fakes;
using YourSolution.Orders.Contracts;
using YourSolution.Orders.Domain.Orders;

namespace YourSolution.Orders.Application.UnitTests.Orders;

public sealed class SubmitOrderCommandHandlerTests
{
    private readonly FakeOrderRepository _repository = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeDomainEventDispatcher _dispatcher = new();
    private readonly FakeIntegrationEventOutbox _outbox = new();

    private SubmitOrderCommandHandler CreateHandler() => new(_repository, _unitOfWork, _dispatcher, _outbox);

    [Fact]
    public async Task Handle_WithExistingOrder_SubmitsAndEnqueuesIntegrationEvent()
    {
        var order = Order.Create("赵六", "CNY", [new OrderLineDraft("键盘", 50m, 1)]);
        order.ClearDomainEvents();
        _repository.Orders[order.Id] = order;

        var result = await CreateHandler().Handle(new SubmitOrderCommand(order.Id), CancellationToken.None);

        result.ShouldBeTrue();
        order.Status.ShouldBe(OrderStatus.Submitted);
        _unitOfWork.SaveCount.ShouldBe(1);
        _dispatcher.DispatchedEvents.Count.ShouldBe(1);

        var integrationEvent = _outbox.EnqueuedEvents.ShouldHaveSingleItem()
            .ShouldBeOfType<OrderSubmittedIntegrationEvent>();
        integrationEvent.OrderId.ShouldBe(order.Id);
        integrationEvent.TotalAmount.ShouldBe(50m);
        integrationEvent.Currency.ShouldBe("CNY");
    }

    [Fact]
    public async Task Handle_WithUnknownOrder_ThrowsNotFoundException()
    {
        await Should.ThrowAsync<NotFoundException>(
            async () => await CreateHandler().Handle(new SubmitOrderCommand(Guid.NewGuid()), CancellationToken.None));
    }
}
