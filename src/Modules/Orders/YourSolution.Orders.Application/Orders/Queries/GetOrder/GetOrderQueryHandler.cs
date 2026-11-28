using Mediator;
using YourSolution.Orders.Application.Orders.Abstractions;
using YourSolution.Orders.Application.Orders.Dtos;

namespace YourSolution.Orders.Application.Orders.Queries.GetOrder;

public sealed class GetOrderQueryHandler(IOrderReadRepository readRepository)
    : IRequestHandler<GetOrderQuery, OrderDto?>
{
    public ValueTask<OrderDto?> Handle(GetOrderQuery request, CancellationToken cancellationToken)
        => new(readRepository.GetByIdAsync(request.OrderId, cancellationToken));
}
