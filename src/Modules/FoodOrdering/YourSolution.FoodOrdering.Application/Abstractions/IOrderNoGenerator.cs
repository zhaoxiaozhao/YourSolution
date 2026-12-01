namespace YourSolution.FoodOrdering.Application.Abstractions;

/// <summary>订单号生成端口：由基础设施实现（UTC 时间 + 6 位随机数）。</summary>
public interface IOrderNoGenerator
{
    string Next();
}
