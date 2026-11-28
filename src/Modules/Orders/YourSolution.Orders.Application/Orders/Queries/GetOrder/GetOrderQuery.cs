using Mediator;
using YourSolution.Orders.Application.Orders.Dtos;

namespace YourSolution.Orders.Application.Orders.Queries.GetOrder;

public sealed record GetOrderQuery(Guid OrderId) : IRequest<OrderDto?>;
