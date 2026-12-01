using YourSolution.FoodOrdering.Application.Orders.Commands.CreateOrder;
using YourSolution.FoodOrdering.Application.Orders.Dtos;
using YourSolution.FoodOrdering.Application.Orders.Queries.GetOrder;

namespace YourSolution.FoodOrdering.Api.Contracts;

public sealed record CreateFoodOrderRequest(
    Guid UserId,
    Guid MerchantId,
    DeliveryRequest? Delivery,
    string? Note,
    string? Currency,
    IReadOnlyList<FoodOrderItemRequest>? Items);

public sealed record DeliveryRequest(string ReceiverName, string Phone, string Address);

public sealed record FoodOrderItemRequest(
    Guid MerchantId,
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity);

public sealed record CreateFoodOrderResponse(
    Guid Id,
    string OrderNo,
    string Status,
    decimal ItemsTotal,
    decimal DiscountTotal,
    decimal TotalAmount,
    string Currency);

public sealed record FoodOrderResponse(
    Guid Id,
    string OrderNo,
    Guid UserId,
    Guid MerchantId,
    string Status,
    string? Note,
    DeliveryResponse Delivery,
    IReadOnlyList<FoodOrderItemResponse> Items,
    decimal ItemsTotal,
    decimal DiscountTotal,
    decimal TotalAmount,
    string Currency,
    DateTimeOffset CreatedAt);

public sealed record DeliveryResponse(string ReceiverName, string Phone, string Address);

public sealed record FoodOrderItemResponse(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);

public static class FoodOrderContractMapping
{
    public static CreateOrderCommand ToCommand(this CreateFoodOrderRequest request)
        => new(
            request.UserId,
            request.MerchantId,
            request.Delivery is null
                ? new CreateOrderDelivery(string.Empty, string.Empty, string.Empty)
                : new CreateOrderDelivery(request.Delivery.ReceiverName, request.Delivery.Phone, request.Delivery.Address),
            request.Note,
            request.Currency,
            request.Items is null
                ? []
                : request.Items
                    .Select(item => new CreateOrderItem(
                        item.MerchantId,
                        item.ProductId,
                        item.ProductName,
                        item.UnitPrice,
                        item.Quantity))
                    .ToArray());

    public static GetOrderQuery ToQuery(this Guid orderId, Guid userId) => new(orderId, userId);

    public static CreateFoodOrderResponse ToResponse(this CreateOrderResult result)
        => new(
            result.Id,
            result.OrderNo,
            result.Status,
            result.ItemsTotal,
            result.DiscountTotal,
            result.TotalAmount,
            result.Currency);

    public static FoodOrderResponse ToResponse(this OrderDto order)
        => new(
            order.Id,
            order.OrderNo,
            order.UserId,
            order.MerchantId,
            order.Status,
            order.Note,
            new DeliveryResponse(order.Delivery.ReceiverName, order.Delivery.Phone, order.Delivery.Address),
            order.Items
                .Select(item => new FoodOrderItemResponse(
                    item.ProductId,
                    item.ProductName,
                    item.UnitPrice,
                    item.Quantity,
                    item.LineTotal))
                .ToArray(),
            order.ItemsTotal,
            order.DiscountTotal,
            order.TotalAmount,
            order.Currency,
            order.CreatedAt);
}
