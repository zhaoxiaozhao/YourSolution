using YourSolution.Orders.Application.Orders.Commands.CreateOrder;
using YourSolution.Orders.Application.Orders.Commands.SubmitOrder;
using YourSolution.Orders.Application.Orders.Queries.GetOrder;

namespace YourSolution.Orders.Api.Contracts;

public sealed record CreateOrderRequest(
    string CustomerName,
    IReadOnlyList<CreateOrderLineRequest> Lines,
    string Currency = "CNY");

public sealed record CreateOrderLineRequest(string ProductName, decimal UnitPrice, int Quantity);

public sealed record CreateOrderResponse(Guid Id);

public static class OrderContractMapping
{
    public static CreateOrderCommand ToCommand(this CreateOrderRequest request)
        => new(
            request.CustomerName,
            request.Currency,
            request.Lines
                .Select(line => new CreateOrderLine(line.ProductName, line.UnitPrice, line.Quantity))
                .ToArray());

    public static SubmitOrderCommand ToCommand(this Guid orderId) => new(orderId);

    public static GetOrderQuery ToQuery(this Guid orderId) => new(orderId);
}
