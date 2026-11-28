using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using YourSolution.Billing.Contracts;
using YourSolution.Billing.Domain;
using YourSolution.Billing.Infrastructure.Persistence;
using YourSolution.BuildingBlocks.Application.Messaging;
using YourSolution.Orders.Contracts;

namespace YourSolution.Billing.Api.FunctionalTests;

public sealed class InvoiceEndpointsTests : IClassFixture<BillingApiFactory>
{
    private readonly BillingApiFactory _factory;
    private readonly HttpClient _client;

    public InvoiceEndpointsTests(BillingApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetByOrderAndVoid_FlowWorks()
    {
        var invoice = await SeedInvoiceAsync(150.75m);

        var byOrder = await _client.GetFromJsonAsync<InvoiceSummary>($"/api/invoices/by-order/{invoice.OrderId}");
        byOrder.ShouldNotBeNull();
        byOrder!.Status.ShouldBe("Issued");
        byOrder.Amount.ShouldBe(150.75m);

        var voidResponse = await _client.PostAsync($"/api/invoices/{invoice.Id}/void", content: null);
        voidResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var voided = await _client.GetFromJsonAsync<InvoiceSummary>($"/api/invoices/{invoice.Id}");
        voided!.Status.ShouldBe("Voided");
        voided.VoidedAt.ShouldNotBeNull();

        var secondVoid = await _client.PostAsync($"/api/invoices/{invoice.Id}/void", content: null);
        secondVoid.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task GetInvoice_UnknownId_Returns404()
    {
        var response = await _client.GetAsync($"/api/invoices/{Guid.NewGuid()}");
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public void OrderSubmittedHandler_IsRegistered()
    {
        using var scope = _factory.Services.CreateScope();

        scope.ServiceProvider
            .GetServices<IIntegrationEventHandler<OrderSubmittedIntegrationEvent>>()
            .ShouldNotBeEmpty();
    }

    private async Task<Invoice> SeedInvoiceAsync(decimal amount)
    {
        var orderId = Guid.NewGuid();
        var invoice = Invoice.Issue(orderId, "钱七", amount, "CNY");

        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
        dbContext.Invoices.Add(invoice);
        await dbContext.SaveChangesAsync();

        return invoice;
    }
}
