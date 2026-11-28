using Mediator;
using YourSolution.BuildingBlocks.Application.Exceptions;
using YourSolution.Orders.Application.Abstractions;
using YourSolution.Orders.Contracts;
using YourSolution.Orders.Domain.Orders;

namespace YourSolution.Orders.Application.Orders.Commands.SubmitOrder;

public sealed class SubmitOrderCommandHandler(
    IOrderRepository orders,
    IUnitOfWork unitOfWork,
    IDomainEventDispatcher domainEventDispatcher,
    IIntegrationEventOutbox outbox)
    : IRequestHandler<SubmitOrderCommand, bool>
{
    public async ValueTask<bool> Handle(SubmitOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(request.OrderId, cancellationToken)
                    ?? throw new NotFoundException("订单", request.OrderId);

        order.Submit();

        outbox.Enqueue(new OrderSubmittedIntegrationEvent(
            order.Id,
            order.CustomerName,
            order.Total.Amount,
            order.Currency,
            DateTimeOffset.UtcNow));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        await domainEventDispatcher.DispatchAsync(order.DomainEvents, cancellationToken);
        order.ClearDomainEvents();

        return true;
    }
}
