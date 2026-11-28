using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace YourSolution.BuildingBlocks.Observability;

/// <summary>
/// 可观测性统一入口：trace / metrics / 结构化日志。
/// 可用 Observability:Enabled=false 关闭（测试与不需要导出的场景）；
/// Observability:OtlpEndpoint 留空时不导出 OTLP，仅在 API 暴露 /metrics。
/// </summary>
public static class ObservabilityExtensions
{
    public const string EnabledKey = "Observability:Enabled";

    public const string OtlpEndpointKey = "Observability:OtlpEndpoint";

    public static IHostApplicationBuilder AddYourSolutionObservability(
        this IHostApplicationBuilder builder,
        string serviceName)
    {
        if (bool.TryParse(builder.Configuration[EnabledKey], out var enabled) && !enabled)
        {
            return builder;
        }

        var otlpEndpoint = builder.Configuration[OtlpEndpointKey];

        builder.Logging.ClearProviders();
        builder.Logging.AddJsonConsole(options =>
        {
            options.IncludeScopes = true;
            options.UseUtcTimestamp = true;
            options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ ";
        });
        builder.Logging.Configure(options =>
            options.ActivityTrackingOptions =
                ActivityTrackingOptions.TraceId |
                ActivityTrackingOptions.SpanId |
                ActivityTrackingOptions.ParentId |
                ActivityTrackingOptions.Tags |
                ActivityTrackingOptions.Baggage);

        builder.Services
            .AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(serviceName))
            .WithTracing(tracing =>
            {
                tracing
                    .AddSource(TelemetryNames.MessagingActivitySource)
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddEntityFrameworkCoreInstrumentation();

                if (!string.IsNullOrWhiteSpace(otlpEndpoint))
                {
                    tracing.AddOtlpExporter(otlp => otlp.Endpoint = new Uri(otlpEndpoint));
                }
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddPrometheusExporter();

                if (!string.IsNullOrWhiteSpace(otlpEndpoint))
                {
                    metrics.AddOtlpExporter(otlp => otlp.Endpoint = new Uri(otlpEndpoint));
                }
            });

        return builder;
    }
}
