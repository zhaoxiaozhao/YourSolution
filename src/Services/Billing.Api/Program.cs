using Mediator;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using YourSolution.Billing.Api.Endpoints;
using YourSolution.Billing.Infrastructure;
using YourSolution.Billing.Infrastructure.Persistence;
using YourSolution.BuildingBlocks.Api;
using YourSolution.BuildingBlocks.Application;
using YourSolution.BuildingBlocks.Messaging;
using YourSolution.BuildingBlocks.Observability;

var builder = WebApplication.CreateBuilder(args);

builder.AddYourSolutionObservability("billing-api");

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddApiExceptionHandling();
builder.Services.AddBuildingBlocks();
builder.Services.AddRabbitMqMessaging(builder.Configuration);
builder.Services.AddHealthChecks().AddDbContextCheck<BillingDbContext>();

builder.Services.AddBillingModule(builder.Configuration);

builder.Services.AddMediator(options =>
{
    options.ServiceLifetime = ServiceLifetime.Scoped;
    options.Assemblies = [typeof(YourSolution.Billing.Application.DependencyInjection).Assembly];
});

var app = builder.Build();

app.UseExceptionHandler();

app.UseSwagger();
app.UseSwaggerUI();

if (!bool.TryParse(app.Configuration["Observability:Enabled"], out var observabilityEnabled) || observabilityEnabled)
{
    app.UseOpenTelemetryPrometheusScrapingEndpoint();
}

app.MapHealthChecks("/health");
app.MapInvoiceEndpoints();

app.Run();
