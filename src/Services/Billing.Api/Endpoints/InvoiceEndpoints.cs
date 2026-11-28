using Mediator;
using YourSolution.Billing.Application.Commands.VoidInvoice;
using YourSolution.Billing.Application.Queries.GetInvoice;
using YourSolution.Billing.Application.Queries.GetInvoiceByOrder;

namespace YourSolution.Billing.Api.Endpoints;

public static class InvoiceEndpoints
{
    public static IEndpointRouteBuilder MapInvoiceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/invoices")
            .WithTags("Billing");

        group.MapGet("/{invoiceId:guid}", async (
                Guid invoiceId,
                IMediator mediator,
                CancellationToken cancellationToken) =>
            {
                var invoice = await mediator.Send(new GetInvoiceQuery(invoiceId), cancellationToken);
                return invoice is null
                    ? Results.Problem(
                        title: "资源不存在",
                        detail: $"发票 '{invoiceId}' 不存在。",
                        statusCode: StatusCodes.Status404NotFound)
                    : Results.Ok(invoice);
            })
            .WithName("GetInvoice")
            .Produces(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/by-order/{orderId:guid}", async (
                Guid orderId,
                IMediator mediator,
                CancellationToken cancellationToken) =>
            {
                var invoice = await mediator.Send(new GetInvoiceByOrderQuery(orderId), cancellationToken);
                return invoice is null
                    ? Results.Problem(
                        title: "资源不存在",
                        detail: $"订单 '{orderId}' 尚未开具发票。",
                        statusCode: StatusCodes.Status404NotFound)
                    : Results.Ok(invoice);
            })
            .WithName("GetInvoiceByOrder")
            .Produces(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{invoiceId:guid}/void", async (
                Guid invoiceId,
                IMediator mediator,
                CancellationToken cancellationToken) =>
            {
                await mediator.Send(new VoidInvoiceCommand(invoiceId), cancellationToken);
                return Results.NoContent();
            })
            .WithName("VoidInvoice")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}
