using Mediator;
using YourSolution.FoodOrdering.Api.Contracts;

namespace YourSolution.FoodOrdering.Api.Endpoints;

public static class FoodOrderEndpoints
{
    public static IEndpointRouteBuilder MapFoodOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/food-orders")
            .WithTags("FoodOrders");

        group.MapPost("/", async (
                CreateFoodOrderRequest request,
                IMediator mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(request.ToCommand(), cancellationToken);
                return Results.Created($"/api/food-orders/{result.Id}", result.ToResponse());
            })
            .WithName("CreateFoodOrder")
            .Produces<CreateFoodOrderResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{orderId:guid}", async (
                Guid orderId,
                Guid? userId,
                IMediator mediator,
                CancellationToken cancellationToken) =>
            {
                var order = await mediator.Send(orderId.ToQuery(userId ?? Guid.Empty), cancellationToken);
                return order is null
                    ? Results.Problem(
                        title: "资源不存在",
                        detail: $"订单 '{orderId}' 不存在。",
                        statusCode: StatusCodes.Status404NotFound)
                    : Results.Ok(order.ToResponse());
            })
            .WithName("GetFoodOrder")
            .Produces<FoodOrderResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
