using Mediator;

namespace YourSolution.Orders.Application.Orders.Commands.SubmitOrder;

public sealed record SubmitOrderCommand(Guid OrderId) : IRequest<bool>;
