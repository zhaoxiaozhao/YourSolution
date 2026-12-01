namespace YourSolution.FoodOrdering.Application.Orders.Dtos;

public sealed record OrderDto(
    Guid Id,
    string OrderNo,
    Guid UserId,
    Guid MerchantId,
    string Status,
    string? Note,
    DeliveryDto Delivery,
    IReadOnlyList<OrderItemDto> Items,
    decimal ItemsTotal,
    decimal DiscountTotal,
    decimal TotalAmount,
    string Currency,
    DateTimeOffset CreatedAt);

public sealed record DeliveryDto(string ReceiverName, string Phone, string Address);

public sealed record OrderItemDto(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);

public sealed record CreateOrderResult(
    Guid Id,
    string OrderNo,
    string Status,
    decimal ItemsTotal,
    decimal DiscountTotal,
    decimal TotalAmount,
    string Currency);
