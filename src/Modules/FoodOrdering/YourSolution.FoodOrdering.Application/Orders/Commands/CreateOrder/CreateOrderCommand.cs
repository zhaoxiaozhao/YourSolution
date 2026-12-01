using Mediator;
using YourSolution.FoodOrdering.Application.Orders.Dtos;

namespace YourSolution.FoodOrdering.Application.Orders.Commands.CreateOrder;

public sealed record CreateOrderCommand(
    Guid UserId,
    Guid MerchantId,
    CreateOrderDelivery Delivery,
    string? Note,
    string? Currency,
    IReadOnlyList<CreateOrderItem> Items) : IRequest<CreateOrderResult>;

public sealed record CreateOrderDelivery(string ReceiverName, string Phone, string Address);

public sealed record CreateOrderItem(
    Guid MerchantId,
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity);
