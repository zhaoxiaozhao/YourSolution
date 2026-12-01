using System.Reflection;
using NetArchTest.Rules;
using Shouldly;

namespace YourSolution.ArchitectureTests;

/// <summary>
/// 固化多服务边界：模块内四层方向、模块间仅 Contracts、服务宿主互不引用对方内部、契约不依赖框架。
/// </summary>
public sealed class LayerDependencyTests
{
    private static readonly Assembly BuildingBlocksDomain =
        typeof(YourSolution.BuildingBlocks.Domain.ValueObject).Assembly;

    private static readonly Assembly BuildingBlocksApplication =
        typeof(YourSolution.BuildingBlocks.Application.DependencyInjection).Assembly;

    private static readonly Assembly BuildingBlocksApi =
        typeof(YourSolution.BuildingBlocks.Api.GlobalExceptionHandler).Assembly;

    private static readonly Assembly BuildingBlocksMessaging =
        typeof(YourSolution.BuildingBlocks.Messaging.IEventBus).Assembly;

    private static readonly Assembly BuildingBlocksObservability =
        typeof(YourSolution.BuildingBlocks.Observability.ObservabilityExtensions).Assembly;

    private static readonly Assembly OrdersDomain =
        typeof(YourSolution.Orders.Domain.Orders.Order).Assembly;

    private static readonly Assembly OrdersApplication =
        typeof(YourSolution.Orders.Application.DependencyInjection).Assembly;

    private static readonly Assembly OrdersInfrastructure =
        typeof(YourSolution.Orders.Infrastructure.DependencyInjection).Assembly;

    private static readonly Assembly OrdersContracts =
        typeof(YourSolution.Orders.Contracts.IntegrationEvent).Assembly;

    private static readonly Assembly BillingDomain =
        typeof(YourSolution.Billing.Domain.Invoice).Assembly;

    private static readonly Assembly BillingApplication =
        typeof(YourSolution.Billing.Application.DependencyInjection).Assembly;

    private static readonly Assembly BillingInfrastructure =
        typeof(YourSolution.Billing.Infrastructure.DependencyInjection).Assembly;

    private static readonly Assembly BillingContracts =
        typeof(YourSolution.Billing.Contracts.InvoiceSummary).Assembly;

    private static readonly Assembly OrdersService =
        typeof(YourSolution.Orders.Api.ApiMarker).Assembly;

    private static readonly Assembly BillingService =
        typeof(YourSolution.Billing.Api.ApiMarker).Assembly;

    private static readonly Assembly BillingWorker =
        typeof(YourSolution.Billing.Worker.BillingWorkerHost).Assembly;

    private static readonly Assembly FoodOrderingDomain =
        typeof(YourSolution.FoodOrdering.Domain.Orders.Order).Assembly;

    private static readonly Assembly FoodOrderingApplication =
        typeof(YourSolution.FoodOrdering.Application.DependencyInjection).Assembly;

    private static readonly Assembly FoodOrderingInfrastructure =
        typeof(YourSolution.FoodOrdering.Infrastructure.DependencyInjection).Assembly;

    private static readonly Assembly FoodOrderingService =
        typeof(YourSolution.FoodOrdering.Api.ApiMarker).Assembly;

    [Fact]
    public void Domain_ShouldNotDependOn_FrameworksOrOuterLayers()
    {
        AssertNoDependency(
            OrdersDomain,
            "YourSolution.Orders.Application",
            "YourSolution.Orders.Infrastructure",
            "YourSolution.Orders.Contracts",
            "YourSolution.Billing",
            "YourSolution.Orders.Api",
            "Microsoft.EntityFrameworkCore",
            "Mediator",
            "FluentValidation",
            "RabbitMQ");

        AssertNoDependency(
            BillingDomain,
            "YourSolution.Billing.Application",
            "YourSolution.Billing.Infrastructure",
            "YourSolution.Orders",
            "YourSolution.Billing.Api",
            "Microsoft.EntityFrameworkCore",
            "Mediator",
            "FluentValidation",
            "RabbitMQ");

        AssertNoDependency(
            FoodOrderingDomain,
            "YourSolution.FoodOrdering.Application",
            "YourSolution.FoodOrdering.Infrastructure",
            "YourSolution.Orders",
            "YourSolution.Billing",
            "YourSolution.FoodOrdering.Api",
            "Microsoft.EntityFrameworkCore",
            "Mediator",
            "FluentValidation",
            "RabbitMQ");
    }

    [Fact]
    public void Application_ShouldNotDependOn_OwnInfrastructureOrOtherModules()
    {
        AssertNoDependency(
            OrdersApplication,
            "YourSolution.Orders.Infrastructure",
            "YourSolution.Billing",
            "YourSolution.Orders.Api",
            "Microsoft.EntityFrameworkCore",
            "RabbitMQ");

        AssertNoDependency(
            BillingApplication,
            "YourSolution.Billing.Infrastructure",
            "YourSolution.Orders.Domain",
            "YourSolution.Orders.Application",
            "YourSolution.Orders.Infrastructure",
            "YourSolution.Billing.Api",
            "Microsoft.EntityFrameworkCore",
            "RabbitMQ");

        AssertNoDependency(
            FoodOrderingApplication,
            "YourSolution.FoodOrdering.Infrastructure",
            "YourSolution.Orders.Domain",
            "YourSolution.Orders.Application",
            "YourSolution.Orders.Infrastructure",
            "YourSolution.Billing.Domain",
            "YourSolution.Billing.Application",
            "YourSolution.Billing.Infrastructure",
            "YourSolution.FoodOrdering.Api",
            "Microsoft.EntityFrameworkCore",
            "RabbitMQ");
    }

    [Fact]
    public void Contracts_ShouldNotDependOn_Frameworks()
    {
        foreach (var assembly in new[] { OrdersContracts, BillingContracts })
        {
            AssertNoDependency(
                assembly,
                "Mediator",
                "Microsoft.EntityFrameworkCore",
                "RabbitMQ",
                "Microsoft.AspNetCore");
        }

        BillingContracts.GetTypes().ShouldNotBeEmpty();
        OrdersContracts.GetTypes().ShouldNotBeEmpty();
    }

    [Fact]
    public void ServiceHosts_ShouldNotReference_OtherModuleInternals()
    {
        AssertNoDependency(
            OrdersService,
            "YourSolution.Billing.Domain",
            "YourSolution.Billing.Application",
            "YourSolution.Billing.Infrastructure",
            "YourSolution.FoodOrdering.Domain",
            "YourSolution.FoodOrdering.Application",
            "YourSolution.FoodOrdering.Infrastructure");

        AssertNoDependency(
            BillingService,
            "YourSolution.Orders.Domain",
            "YourSolution.Orders.Application",
            "YourSolution.Orders.Infrastructure",
            "YourSolution.FoodOrdering.Domain",
            "YourSolution.FoodOrdering.Application",
            "YourSolution.FoodOrdering.Infrastructure");

        AssertNoDependency(
            BillingWorker,
            "YourSolution.Orders.Domain",
            "YourSolution.Orders.Application",
            "YourSolution.Orders.Infrastructure",
            "YourSolution.FoodOrdering.Domain",
            "YourSolution.FoodOrdering.Application",
            "YourSolution.FoodOrdering.Infrastructure");

        AssertNoDependency(
            FoodOrderingService,
            "YourSolution.Orders.Domain",
            "YourSolution.Orders.Application",
            "YourSolution.Orders.Infrastructure",
            "YourSolution.Billing.Domain",
            "YourSolution.Billing.Application",
            "YourSolution.Billing.Infrastructure");
    }

    [Fact]
    public void Billing_ShouldOnlyReference_OrdersContracts()
    {
        foreach (var assembly in new[] { BillingApplication, BillingInfrastructure })
        {
            AssertNoDependency(
                assembly,
                "YourSolution.Orders.Domain",
                "YourSolution.Orders.Application",
                "YourSolution.Orders.Infrastructure");
        }
    }

    [Fact]
    public void Orders_ShouldNotReference_Billing()
    {
        foreach (var assembly in new[] { OrdersDomain, OrdersApplication, OrdersInfrastructure, OrdersContracts, OrdersService })
        {
            AssertNoDependency(assembly, "YourSolution.Billing", "YourSolution.FoodOrdering");
        }
    }

    [Fact]
    public void FoodOrdering_ShouldNotReference_OtherModules()
    {
        foreach (var assembly in new[] { FoodOrderingDomain, FoodOrderingApplication, FoodOrderingInfrastructure, FoodOrderingService })
        {
            AssertNoDependency(assembly, "YourSolution.Orders", "YourSolution.Billing");
        }
    }

    [Fact]
    public void Infrastructure_ShouldNotDependOn_ServiceHosts()
    {
        AssertNoDependency(OrdersInfrastructure, "YourSolution.Orders.Api", "YourSolution.Billing.Api", "YourSolution.Billing.Worker", "YourSolution.FoodOrdering.Api");
        AssertNoDependency(BillingInfrastructure, "YourSolution.Orders.Api", "YourSolution.Billing.Api", "YourSolution.Billing.Worker", "YourSolution.FoodOrdering.Api");
        AssertNoDependency(FoodOrderingInfrastructure, "YourSolution.Orders.Api", "YourSolution.Billing.Api", "YourSolution.Billing.Worker", "YourSolution.FoodOrdering.Api");
    }

    [Fact]
    public void BuildingBlocks_ShouldNotDependOn_BusinessModules()
    {
        foreach (var assembly in new[] { BuildingBlocksDomain, BuildingBlocksApplication, BuildingBlocksApi, BuildingBlocksMessaging, BuildingBlocksObservability })
        {
            AssertNoDependency(
                assembly,
                "YourSolution.Orders.Domain",
                "YourSolution.Orders.Application",
                "YourSolution.Orders.Infrastructure",
                "YourSolution.Billing.Domain",
                "YourSolution.Billing.Application",
                "YourSolution.Billing.Infrastructure",
                "YourSolution.FoodOrdering.Domain",
                "YourSolution.FoodOrdering.Application",
                "YourSolution.FoodOrdering.Infrastructure",
                "YourSolution.Orders.Api",
                "YourSolution.Billing.Api",
                "YourSolution.Billing.Worker",
                "YourSolution.FoodOrdering.Api");
        }
    }

    [Fact]
    public void ServiceHosts_ShouldExpose_ApiMarker()
    {
        OrdersService.GetTypes().ShouldContain(type => type.Name == "ApiMarker");
        BillingService.GetTypes().ShouldContain(type => type.Name == "ApiMarker");
        FoodOrderingService.GetTypes().ShouldContain(type => type.Name == "ApiMarker");
    }

    private static void AssertNoDependency(Assembly assembly, params string[] forbiddenNamespaces)
    {
        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOnAny(forbiddenNamespaces)
            .GetResult();

        var failures = result.FailingTypeNames ?? Enumerable.Empty<string>();
        result.IsSuccessful.ShouldBeTrue(
            $"{assembly.GetName().Name} 违反依赖规则，问题类型：{string.Join(", ", failures)}");
    }
}
