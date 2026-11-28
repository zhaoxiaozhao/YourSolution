using Mediator;

namespace YourSolution.Orders.Application.Orders.Commands.CreateOrder;

public sealed record CreateOrderCommand(
    string CustomerName,
    string Currency,
    IReadOnlyList<CreateOrderLine> Lines) : IRequest<Guid>;

public sealed record CreateOrderLine(string ProductName, decimal UnitPrice, int Quantity);
