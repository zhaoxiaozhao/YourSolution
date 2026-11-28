using Shouldly;
using YourSolution.Orders.Application.Orders.Commands.CreateOrder;
using YourSolution.Orders.Application.UnitTests.Fakes;

namespace YourSolution.Orders.Application.UnitTests.Orders;

public sealed class CreateOrderCommandHandlerTests
{
    [Fact]
    public async Task Handle_PersistsOrder_SavesOnceAndDispatchesDomainEvents()
    {
        var repository = new FakeOrderRepository();
        var unitOfWork = new FakeUnitOfWork();
        var dispatcher = new FakeDomainEventDispatcher();
        var handler = new CreateOrderCommandHandler(repository, unitOfWork, dispatcher);

        var command = new CreateOrderCommand(
            "李四",
            "CNY",
            [new CreateOrderLine("键盘", 100m, 2)]);

        var orderId = await handler.Handle(command, CancellationToken.None);

        repository.Orders.ShouldContainKey(orderId);
        repository.Orders[orderId].Total.Amount.ShouldBe(200m);
        unitOfWork.SaveCount.ShouldBe(1);
        dispatcher.DispatchedEvents.Count.ShouldBe(1);
        repository.Orders[orderId].DomainEvents.ShouldBeEmpty();
    }
}
