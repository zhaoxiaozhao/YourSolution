using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using YourSolution.Orders.Api.Contracts;
using YourSolution.Orders.Application.Orders.Dtos;
using YourSolution.Orders.Contracts;
using YourSolution.Orders.Infrastructure.Persistence;

namespace YourSolution.Orders.Api.FunctionalTests;

public sealed class OrderEndpointsTests : IClassFixture<OrdersApiFactory>
{
    private readonly OrdersApiFactory _factory;
    private readonly HttpClient _client;

    public OrderEndpointsTests(OrdersApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateGetSubmit_FlowWorks_AndOutboxPublishesEvent()
    {
        var orderId = await CreateOrderAsync("王五", 100m, 2);

        var order = await _client.GetFromJsonAsync<OrderDto>($"/api/orders/{orderId}");
        order.ShouldNotBeNull();
        order!.Status.ShouldBe("Pending");
        order.TotalAmount.ShouldBe(200m);

        var submitResponse = await _client.PostAsync($"/api/orders/{orderId}/submit", content: null);
        submitResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var submitted = await _client.GetFromJsonAsync<OrderDto>($"/api/orders/{orderId}");
        submitted!.Status.ShouldBe("Submitted");

        var published = await WaitForPublishedEventAsync(orderId);
        published.EventType.ShouldBe(OrderSubmittedIntegrationEvent.TypeName);
        published.Payload.ShouldContain(orderId.ToString());

        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var messages = await dbContext.OutboxMessages.ToListAsync();
        messages.ShouldHaveSingleItem().ProcessedAt.ShouldNotBeNull();
    }

    [Fact]
    public async Task Create_WithInvalidPayload_Returns400ValidationProblem()
    {
        var request = new
        {
            customerName = "",
            currency = "CNY",
            lines = Array.Empty<object>()
        };

        var response = await _client.PostAsJsonAsync("/api/orders", request);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("请求参数校验失败");
    }

    [Fact]
    public async Task Submit_UnknownOrder_Returns404()
    {
        var response = await _client.PostAsync($"/api/orders/{Guid.NewGuid()}/submit", content: null);
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private async Task<Guid> CreateOrderAsync(string customerName, decimal unitPrice, int quantity)
    {
        var request = new
        {
            customerName,
            currency = "CNY",
            lines = new[] { new { productName = "键盘", unitPrice, quantity } }
        };

        var response = await _client.PostAsJsonAsync("/api/orders", request);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        var created = await response.Content.ReadFromJsonAsync<CreateOrderResponse>();
        created.ShouldNotBeNull();
        return created!.Id;
    }

    private async Task<(string EventType, string Payload)> WaitForPublishedEventAsync(Guid orderId)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(10);

        while (DateTimeOffset.UtcNow < deadline)
        {
            if (_factory.EventBus.Messages.Any(message => message.Payload.Contains(orderId.ToString())))
            {
                return _factory.EventBus.Messages.First(message => message.Payload.Contains(orderId.ToString()));
            }

            await Task.Delay(200);
        }

        throw new TimeoutException("Outbox 事件未在预期时间内发布。");
    }
}
