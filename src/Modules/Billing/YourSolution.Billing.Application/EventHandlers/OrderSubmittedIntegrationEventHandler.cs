using Microsoft.Extensions.Logging;
using YourSolution.Billing.Application.Abstractions;
using YourSolution.Billing.Application.Exceptions;
using YourSolution.Billing.Domain;
using YourSolution.BuildingBlocks.Application.Messaging;
using YourSolution.Orders.Contracts;

namespace YourSolution.Billing.Application.EventHandlers;

/// <summary>
/// 订单提交事件的消费者：幂等开票。
/// 幂等来源是「按订单号查重」+ 数据库唯一索引，允许消息重复投递。
/// </summary>
public sealed class OrderSubmittedIntegrationEventHandler(
    IInvoiceRepository invoices,
    IInvoiceUnitOfWork unitOfWork,
    ILogger<OrderSubmittedIntegrationEventHandler> logger)
    : IIntegrationEventHandler<OrderSubmittedIntegrationEvent>
{
    public async Task HandleAsync(
        OrderSubmittedIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        var existing = await invoices.GetByOrderIdAsync(integrationEvent.OrderId, cancellationToken);

        if (existing is not null)
        {
            logger.LogInformation("订单 {OrderId} 已开具发票，跳过重复事件。", integrationEvent.OrderId);
            return;
        }

        var invoice = Invoice.Issue(
            integrationEvent.OrderId,
            integrationEvent.CustomerName,
            integrationEvent.TotalAmount,
            integrationEvent.Currency);

        await invoices.AddAsync(invoice, cancellationToken);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateInvoiceException)
        {
            // 并发重复消息：唯一索引 ux_invoices_order_id 兜底，按幂等成功处理（消息 ack，不进死信）。
            logger.LogInformation("订单 {OrderId} 已开具发票（并发重复消息），按幂等处理。", integrationEvent.OrderId);
            return;
        }

        logger.LogInformation("已为订单 {OrderId} 开具发票 {InvoiceId}。", integrationEvent.OrderId, invoice.Id);
    }
}
