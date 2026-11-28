using Mediator;
using YourSolution.Orders.Application.Abstractions;
using YourSolution.Orders.Domain.Orders;

namespace YourSolution.Orders.Application.Orders.Commands.CreateOrder;

public sealed class CreateOrderCommandHandler(
    IOrderRepository orders,
    IUnitOfWork unitOfWork,
    IDomainEventDispatcher domainEventDispatcher)
    : IRequestHandler<CreateOrderCommand, Guid>
{
    public async ValueTask<Guid> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        var drafts = request.Lines
            .Select(line => new OrderLineDraft(line.ProductName, line.UnitPrice, line.Quantity))
            .ToArray();

        var order = Order.Create(request.CustomerName, request.Currency, drafts);

        await orders.AddAsync(order, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await domainEventDispatcher.DispatchAsync(order.DomainEvents, cancellationToken);
        order.ClearDomainEvents();

        return order.Id;
    }
}
