namespace YourSolution.Orders.Application.Orders.Dtos;

public sealed record OrderDto(
    Guid Id,
    string CustomerName,
    string Status,
    string Currency,
    decimal TotalAmount,
    DateTimeOffset CreatedAt,
    IReadOnlyList<OrderLineDto> Lines);

public sealed record OrderLineDto(
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);
