using Mediator;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using YourSolution.BuildingBlocks.Api;
using YourSolution.BuildingBlocks.Application;
using YourSolution.BuildingBlocks.Observability;
using YourSolution.FoodOrdering.Api.Endpoints;
using YourSolution.FoodOrdering.Infrastructure;
using YourSolution.FoodOrdering.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.AddYourSolutionObservability("foodordering-api");

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddApiExceptionHandling();
builder.Services.AddBuildingBlocks();
builder.Services.AddHealthChecks().AddDbContextCheck<FoodOrderingDbContext>();

builder.Services.AddFoodOrderingModule(builder.Configuration);

builder.Services.AddMediator(options =>
{
    options.ServiceLifetime = ServiceLifetime.Scoped;
    options.Assemblies = [typeof(YourSolution.FoodOrdering.Application.DependencyInjection).Assembly];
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
app.MapFoodOrderEndpoints();

app.Run();
