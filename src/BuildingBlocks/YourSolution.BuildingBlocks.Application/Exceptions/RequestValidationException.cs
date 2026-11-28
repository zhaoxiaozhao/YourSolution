using System.Collections.ObjectModel;

namespace YourSolution.BuildingBlocks.Application.Exceptions;

/// <summary>入参校验失败，由 API 层映射为 400 + ValidationProblemDetails。</summary>
public sealed class RequestValidationException : Exception
{
    public RequestValidationException(IDictionary<string, string[]> errors)
        : base("请求参数校验失败。")
    {
        Errors = new ReadOnlyDictionary<string, string[]>(errors);
    }

    public IReadOnlyDictionary<string, string[]> Errors { get; }
}
