using Mediator;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using YourSolution.BuildingBlocks.Api;
using YourSolution.BuildingBlocks.Application;
using YourSolution.BuildingBlocks.Messaging;
using YourSolution.BuildingBlocks.Observability;
using YourSolution.Orders.Api.Endpoints;
using YourSolution.Orders.Infrastructure;
using YourSolution.Orders.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.AddYourSolutionObservability("orders-api");

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddApiExceptionHandling();
builder.Services.AddBuildingBlocks();
builder.Services.AddRabbitMqMessaging(builder.Configuration);
builder.Services.AddHealthChecks().AddDbContextCheck<OrdersDbContext>();

builder.Services.AddOrdersModule(builder.Configuration);

builder.Services.AddMediator(options =>
{
    options.ServiceLifetime = ServiceLifetime.Scoped;
    options.Assemblies = [typeof(YourSolution.Orders.Application.DependencyInjection).Assembly];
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
app.MapOrderEndpoints();

app.Run();
