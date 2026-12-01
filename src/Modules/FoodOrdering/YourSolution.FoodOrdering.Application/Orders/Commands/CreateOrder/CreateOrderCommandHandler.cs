using Mediator;
using YourSolution.BuildingBlocks.Domain;
using YourSolution.FoodOrdering.Application.Abstractions;
using YourSolution.FoodOrdering.Application.Orders.Dtos;
using YourSolution.FoodOrdering.Domain.Orders;

namespace YourSolution.FoodOrdering.Application.Orders.Commands.CreateOrder;

public sealed class CreateOrderCommandHandler(
    IOrderRepository orders,
    IOrderNoGenerator orderNoGenerator,
    IUnitOfWork unitOfWork,
    IDomainEventDispatcher domainEventDispatcher,
    TimeProvider timeProvider)
    : IRequestHandler<CreateOrderCommand, CreateOrderResult>
{
    private const int MaxOrderNoAttempts = 3;

    public async ValueTask<CreateOrderResult> Handle(
        CreateOrderCommand request,
        CancellationToken cancellationToken)
    {
        var orderNo = await GenerateOrderNoAsync(cancellationToken);

        var delivery = new DeliveryInfo(
            request.Delivery.ReceiverName,
            request.Delivery.Phone,
            request.Delivery.Address);

        var drafts = request.Items
            .Select(item => new OrderItemDraft(
                item.MerchantId,
                item.ProductId,
                item.ProductName,
                item.UnitPrice,
                item.Quantity))
            .ToArray();

        var order = Order.Create(
            request.UserId,
            request.MerchantId,
            delivery,
            request.Note,
            request.Currency,
            drafts,
            orderNo,
            timeProvider.GetUtcNow());

        await orders.AddAsync(order, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await domainEventDispatcher.DispatchAsync(order.DomainEvents, cancellationToken);
        order.ClearDomainEvents();

        return new CreateOrderResult(
            order.Id,
            order.OrderNo,
            order.Status.ToCode(),
            order.ItemsTotal.Amount,
            order.DiscountTotal.Amount,
            order.TotalAmount.Amount,
            order.Currency);
    }

    private async Task<string> GenerateOrderNoAsync(CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < MaxOrderNoAttempts; attempt++)
        {
            var candidate = orderNoGenerator.Next();
            if (!await orders.ExistsByOrderNoAsync(candidate, cancellationToken))
            {
                return candidate;
            }
        }

        throw new DomainException("订单号生成冲突，请重试。");
    }
}
