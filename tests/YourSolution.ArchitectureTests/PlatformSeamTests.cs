using System.Text.RegularExpressions;
using NetArchTest.Rules;
using Shouldly;

namespace YourSolution.ArchitectureTests;

/// <summary>
/// 平台接缝与依赖门禁：外部 SDK 只能出现在指定接缝内，源码不得违反基础约定。
/// 这些规则在初始化时固化，避免后续各开发引入不同实现。
/// </summary>
public sealed class PlatformSeamTests
{
    [Fact]
    public void RabbitMqClient_ShouldOnlyBeReferenced_ByMessagingBuildingBlock()
    {
        var assemblies = new[]
        {
            typeof(YourSolution.Orders.Domain.Orders.Order).Assembly,
            typeof(YourSolution.Orders.Application.DependencyInjection).Assembly,
            typeof(YourSolution.Orders.Infrastructure.DependencyInjection).Assembly,
            typeof(YourSolution.Orders.Contracts.IntegrationEvent).Assembly,
            typeof(YourSolution.Billing.Domain.Invoice).Assembly,
            typeof(YourSolution.Billing.Application.DependencyInjection).Assembly,
            typeof(YourSolution.Billing.Infrastructure.DependencyInjection).Assembly,
            typeof(YourSolution.Billing.Contracts.InvoiceSummary).Assembly,
            typeof(YourSolution.Orders.Api.ApiMarker).Assembly,
            typeof(YourSolution.Billing.Api.ApiMarker).Assembly,
            typeof(YourSolution.Billing.Worker.BillingWorkerHost).Assembly,
            typeof(YourSolution.FoodOrdering.Domain.Orders.Order).Assembly,
            typeof(YourSolution.FoodOrdering.Application.DependencyInjection).Assembly,
            typeof(YourSolution.FoodOrdering.Infrastructure.DependencyInjection).Assembly,
            typeof(YourSolution.FoodOrdering.Api.ApiMarker).Assembly,
            typeof(YourSolution.BuildingBlocks.Domain.ValueObject).Assembly,
            typeof(YourSolution.BuildingBlocks.Application.DependencyInjection).Assembly,
            typeof(YourSolution.BuildingBlocks.Api.GlobalExceptionHandler).Assembly,
            typeof(YourSolution.BuildingBlocks.Observability.ObservabilityExtensions).Assembly
        };

        foreach (var assembly in assemblies)
        {
            var result = Types.InAssembly(assembly)
                .ShouldNot()
                .HaveDependencyOnAny("RabbitMQ.Client")
                .GetResult();

            var failures = result.FailingTypeNames ?? Enumerable.Empty<string>();
            result.IsSuccessful.ShouldBeTrue(
                $"{assembly.GetName().Name} 直接依赖了 RabbitMQ.Client；应改为经 BuildingBlocks.Messaging 的 IEventBus / 消费基类。问题类型：{string.Join(", ", failures)}");
        }
    }

    [Fact]
    public void Source_ShouldNotUse_DateTimeNow()
    {
        var offenders = ScanSourceFiles(@"\bDateTime\.(Now|UtcNow)\b");

        offenders.ShouldBeEmpty(
            $"请统一使用 DateTimeOffset.UtcNow（带时区语义）。违规文件：{string.Join(", ", offenders)}");
    }

    [Fact]
    public void Source_ShouldNotHardcode_LocalServiceUrls()
    {
        var offenders = ScanSourceFiles(@"https?://localhost:\d+");

        offenders.ShouldBeEmpty(
            $"服务地址必须来自配置，不得硬编码。违规文件：{string.Join(", ", offenders)}");
    }

    private static string[] ScanSourceFiles(string pattern)
    {
        var root = FindRepositoryRoot();
        var sourceRoot = Path.Combine(root, "src");
        var regex = new Regex(pattern, RegexOptions.Compiled);

        return Directory
            .EnumerateFiles(sourceRoot, "*.cs", SearchOption.AllDirectories)
            .Where(path => !IsBuildArtifact(path))
            .Where(path => regex.IsMatch(File.ReadAllText(path)))
            .Select(path => Path.GetRelativePath(root, path))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();
    }

    private static bool IsBuildArtifact(string path)
    {
        var separator = Path.DirectorySeparatorChar;
        return path.Contains($"{separator}obj{separator}") || path.Contains($"{separator}bin{separator}");
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "YourSolution.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("找不到仓库根目录（YourSolution.slnx）。");
    }
}
