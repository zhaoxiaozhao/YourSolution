using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using YourSolution.Billing.Contracts;
using YourSolution.Orders.Api.Contracts;
using YourSolution.Orders.Infrastructure.Persistence;

namespace YourSolution.EndToEndTests;

public sealed class OrderToInvoiceFlowTests : IClassFixture<CrossServiceFixture>
{
    private readonly CrossServiceFixture _fixture;

    public OrderToInvoiceFlowTests(CrossServiceFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task SubmitOrder_InOrdersService_EventuallyIssuesInvoice_InBillingService()
    {
        var configuration = _fixture.OrdersServices.GetRequiredService<IConfiguration>();
        configuration.GetConnectionString("OrdersDb").ShouldBe(_fixture.OrdersConnectionString);

        var orderId = await CreateAndSubmitOrderAsync();

        var invoice = await WaitForInvoiceAsync(orderId);

        invoice.OrderId.ShouldBe(orderId);
        invoice.Amount.ShouldBe(321.50m);
        invoice.Currency.ShouldBe("CNY");
        invoice.Status.ShouldBe("Issued");

        using var scope = _fixture.OrdersServices.CreateScope();
        var ordersDbContext = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var outboxMessage = await ordersDbContext.OutboxMessages.SingleAsync();
        outboxMessage.ProcessedAt.ShouldNotBeNull();
    }

    private async Task<Guid> CreateAndSubmitOrderAsync()
    {
        var request = new
        {
            customerName = "跨服务客户",
            currency = "CNY",
            lines = new[] { new { productName = "机械键盘", unitPrice = 321.50m, quantity = 1 } }
        };

        var createResponse = await _fixture.OrdersClient.PostAsJsonAsync("/api/orders", request);
        var createBody = await createResponse.Content.ReadAsStringAsync();
        createResponse.StatusCode.ShouldBe(HttpStatusCode.Created, createBody);

        var created = await createResponse.Content.ReadFromJsonAsync<CreateOrderResponse>();
        created.ShouldNotBeNull();

        var submitResponse = await _fixture.OrdersClient.PostAsync($"/api/orders/{created!.Id}/submit", content: null);
        submitResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        return created.Id;
    }

    private async Task<InvoiceSummary> WaitForInvoiceAsync(Guid orderId)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(60);

        while (DateTimeOffset.UtcNow < deadline)
        {
            var response = await _fixture.BillingClient.GetAsync($"/api/invoices/by-order/{orderId}");

            if (response.StatusCode == HttpStatusCode.OK)
            {
                var invoice = await response.Content.ReadFromJsonAsync<InvoiceSummary>();
                invoice.ShouldNotBeNull();
                return invoice!;
            }

            await Task.Delay(500);
        }

        using var scope = _fixture.OrdersServices.CreateScope();
        var ordersDbContext = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var outbox = await ordersDbContext.OutboxMessages.AsNoTracking().ToListAsync();
        var detail = string.Join(
            " | ",
            outbox.Select(message =>
                $"type={message.Type} processed={message.ProcessedAt:o} retry={message.RetryCount} error={message.Error}"));

        throw new TimeoutException(
            $"订单 {orderId} 的发票未在 60 秒内生成，跨服务链路可能中断。Outbox: {detail}");
    }
}
