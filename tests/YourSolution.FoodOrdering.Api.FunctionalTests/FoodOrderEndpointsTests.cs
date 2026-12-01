using System.Net;
using System.Net.Http.Json;
using Shouldly;
using YourSolution.FoodOrdering.Api.Contracts;

namespace YourSolution.FoodOrdering.Api.FunctionalTests;

public sealed class FoodOrderEndpointsTests : IClassFixture<FoodOrderingApiFactory>
{
    private static readonly Guid MerchantId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();

    private readonly HttpClient _client;

    public FoodOrderEndpointsTests(FoodOrderingApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Create_WithValidRequest_ReturnsCreatedAndCalculatedAmounts()
    {
        var response = await _client.PostAsJsonAsync("/api/food-orders", ValidRequest());

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var created = await response.Content.ReadFromJsonAsync<CreateFoodOrderResponse>();
        created.ShouldNotBeNull();
        created!.OrderNo.Length.ShouldBe(20);
        created.OrderNo.ShouldBeAllDigits();
        created.Status.ShouldBe("PENDING_PAYMENT");
        created.ItemsTotal.ShouldBe(25.00m);
        created.DiscountTotal.ShouldBe(0.00m);
        created.TotalAmount.ShouldBe(29.00m);
        created.Currency.ShouldBe("CNY");
    }

    [Fact]
    public async Task Create_WithMissingDelivery_Returns400()
    {
        var request = ValidRequest() with { Delivery = null };

        var response = await _client.PostAsJsonAsync("/api/food-orders", request);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("请求参数校验失败");
    }

    [Fact]
    public async Task Create_WithZeroUnitPrice_Returns400()
    {
        var request = ValidRequest() with
        {
            Items = [new FoodOrderItemRequest(MerchantId, Guid.NewGuid(), "宫保鸡丁", 0m, 1)]
        };

        var response = await _client.PostAsJsonAsync("/api/food-orders", request);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("单价必须大于 0");
    }

    [Fact]
    public async Task Create_WithItemsFromMultipleMerchants_Returns409()
    {
        var request = ValidRequest() with
        {
            Items =
            [
                new FoodOrderItemRequest(MerchantId, Guid.NewGuid(), "宫保鸡丁", 12.50m, 2),
                new FoodOrderItemRequest(Guid.NewGuid(), Guid.NewGuid(), "鱼香肉丝", 10m, 1)
            ]
        };

        var response = await _client.PostAsJsonAsync("/api/food-orders", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await response.Content.ReadAsStringAsync()).ShouldContain("只能包含一个商家");
    }

    [Fact]
    public async Task Create_WithUnsupportedCurrency_Returns400()
    {
        var request = ValidRequest() with { Currency = "USD" };

        var response = await _client.PostAsJsonAsync("/api/food-orders", request);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("人民币");
    }

    [Fact]
    public async Task Get_ByOwner_ReturnsOrder()
    {
        var created = await CreateOrderAsync();

        var response = await _client.GetAsync($"/api/food-orders/{created.Id}?userId={UserId}");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var order = await response.Content.ReadFromJsonAsync<FoodOrderResponse>();
        order.ShouldNotBeNull();
        order!.Id.ShouldBe(created.Id);
        order.Status.ShouldBe("PENDING_PAYMENT");
        order.TotalAmount.ShouldBe(29.00m);
        order.Items.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Get_ByAnotherUser_Returns404()
    {
        var created = await CreateOrderAsync();

        var response = await _client.GetAsync($"/api/food-orders/{created.Id}?userId={Guid.NewGuid()}");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Get_UnknownOrder_Returns404()
    {
        var response = await _client.GetAsync($"/api/food-orders/{Guid.NewGuid()}?userId={UserId}");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private async Task<CreateFoodOrderResponse> CreateOrderAsync()
    {
        var response = await _client.PostAsJsonAsync("/api/food-orders", ValidRequest());
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        var created = await response.Content.ReadFromJsonAsync<CreateFoodOrderResponse>();
        created.ShouldNotBeNull();
        return created!;
    }

    private static CreateFoodOrderRequest ValidRequest()
        => new(
            UserId,
            MerchantId,
            new DeliveryRequest("张三", "13800138000", "上海市浦东新区 1 号"),
            Note: "少放辣",
            Currency: null,
            Items: [new FoodOrderItemRequest(MerchantId, Guid.NewGuid(), "宫保鸡丁", 12.50m, 2)]);
}

internal static class OrderNoAssertions
{
    public static void ShouldBeAllDigits(this string value)
        => value.All(char.IsAsciiDigit).ShouldBeTrue($"订单号 '{value}' 必须全部为数字。");
}
