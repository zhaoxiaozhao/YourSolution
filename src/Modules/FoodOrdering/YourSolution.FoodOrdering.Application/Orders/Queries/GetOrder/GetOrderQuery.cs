using Mediator;
using YourSolution.FoodOrdering.Application.Orders.Dtos;

namespace YourSolution.FoodOrdering.Application.Orders.Queries.GetOrder;

public sealed record GetOrderQuery(Guid OrderId, Guid UserId) : IRequest<OrderDto?>;
