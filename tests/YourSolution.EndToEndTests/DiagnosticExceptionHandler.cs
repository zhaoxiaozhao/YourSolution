using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace YourSolution.EndToEndTests;

/// <summary>e2e 诊断用：把完整异常写入响应，便于定位跨进程失败。</summary>
internal sealed class DiagnosticExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsync(exception.ToString(), cancellationToken);
        return true;
    }
}
