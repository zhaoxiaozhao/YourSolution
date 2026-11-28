using System.Diagnostics;
using System.Text;

namespace YourSolution.BuildingBlocks.Messaging;

/// <summary>W3C trace context 在 RabbitMQ 消息头中的注入与提取。</summary>
internal static class TraceContextPropagation
{
    public static void Inject(Activity activity, IDictionary<string, object?> headers)
        => DistributedContextPropagator.Current.Inject(activity, headers, Setter);

    public static ActivityContext Extract(IDictionary<string, object?>? headers)
    {
        if (headers is null || headers.Count == 0)
        {
            return default;
        }

        var carrier = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in headers)
        {
            carrier[key] = Decode(value);
        }

        DistributedContextPropagator.Current.ExtractTraceIdAndState(
            carrier,
            Getter,
            out var traceParent,
            out var traceState);

        return ActivityContext.TryParse(traceParent, traceState, out var context)
            ? context
            : default;
    }

    private static void Setter(object? carrier, string name, string? value)
    {
        if (carrier is IDictionary<string, object?> headers && value is not null)
        {
            headers[name] = value;
        }
    }

    private static void Getter(object? carrier, string name, out string? value, out IEnumerable<string>? values)
    {
        var source = (Dictionary<string, string?>)carrier!;
        value = source.TryGetValue(name, out var found) ? found : null;
        values = null;
    }

    private static string? Decode(object? value)
        => value switch
        {
            byte[] bytes => Encoding.UTF8.GetString(bytes),
            string text => text,
            null => null,
            _ => value.ToString()
        };
}
