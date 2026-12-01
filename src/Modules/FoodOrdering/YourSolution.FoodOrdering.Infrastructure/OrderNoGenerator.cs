using System.Globalization;
using System.Security.Cryptography;
using YourSolution.FoodOrdering.Application.Abstractions;

namespace YourSolution.FoodOrdering.Infrastructure;

/// <summary>订单号生成：UTC 时间 yyyyMMddHHmmss + 6 位随机数（共 20 位）。</summary>
public sealed class OrderNoGenerator(TimeProvider timeProvider) : IOrderNoGenerator
{
    public string Next()
    {
        var timestamp = timeProvider.GetUtcNow().ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        var suffix = RandomNumberGenerator.GetInt32(0, 1_000_000);

        return $"{timestamp}{suffix:D6}";
    }
}
