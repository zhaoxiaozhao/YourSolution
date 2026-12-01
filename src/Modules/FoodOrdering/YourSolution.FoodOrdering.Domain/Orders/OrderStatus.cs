using YourSolution.BuildingBlocks.Domain;

namespace YourSolution.FoodOrdering.Domain.Orders;

public enum OrderStatus
{
    PendingPayment = 0
}

/// <summary>订单状态对外编码（需求使用 PENDING_PAYMENT 这类大写下划线编码）。</summary>
public static class OrderStatusCodes
{
    public const string PendingPayment = "PENDING_PAYMENT";

    public static string ToCode(this OrderStatus status) => status switch
    {
        OrderStatus.PendingPayment => PendingPayment,
        _ => throw new DomainException($"未知订单状态：{status}。")
    };

    public static OrderStatus FromCode(string code) => code switch
    {
        PendingPayment => OrderStatus.PendingPayment,
        _ => throw new DomainException($"未知订单状态码：{code}。")
    };
}
