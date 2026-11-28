using Mediator;
using YourSolution.Orders.Api.Contracts;

namespace YourSolution.Orders.Api.Endpoints;

public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/orders")
            .WithTags("Orders");

        group.MapPost("/", async (
                CreateOrderRequest request,
                IMediator mediator,
                CancellationToken cancellationToken) =>
            {
                var orderId = await mediator.Send(request.ToCommand(), cancellationToken);
                return Results.Created($"/api/orders/{orderId}", new CreateOrderResponse(orderId));
            })
            .WithName("CreateOrder")
            .Produces<CreateOrderResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        group.MapPost("/{orderId:guid}/submit", async (
                Guid orderId,
                IMediator mediator,
                CancellationToken cancellationToken) =>
            {
                await mediator.Send(orderId.ToCommand(), cancellationToken);
                return Results.NoContent();
            })
            .WithName("SubmitOrder")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{orderId:guid}", async (
                Guid orderId,
                IMediator mediator,
                CancellationToken cancellationToken) =>
            {
                var order = await mediator.Send(orderId.ToQuery(), cancellationToken);
                return order is null
                    ? Results.Problem(
                        title: "资源不存在",
                        detail: $"订单 '{orderId}' 不存在。",
                        statusCode: StatusCodes.Status404NotFound)
                    : Results.Ok(order);
            })
            .WithName("GetOrder")
            .Produces(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
