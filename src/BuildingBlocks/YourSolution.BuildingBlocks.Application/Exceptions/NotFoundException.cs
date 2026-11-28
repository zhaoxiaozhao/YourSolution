namespace YourSolution.BuildingBlocks.Application.Exceptions;

/// <summary>请求的资源不存在，由 API 层映射为 404。</summary>
public sealed class NotFoundException(string resource, object key)
    : Exception($"{resource} '{key}' 不存在。")
{
    public string Resource { get; } = resource;

    public object Key { get; } = key;
}
