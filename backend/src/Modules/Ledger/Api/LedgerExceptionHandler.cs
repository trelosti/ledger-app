using Ledger.Infrastructure;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Ledger.Api;

internal sealed partial class LedgerExceptionHandler(ILogger<LedgerExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        LogFailure(exception, httpContext.Request.Method, httpContext.Request.Path);

        var problem = DatabaseAvailability.IsUnavailable(exception)
            ? Problems.ServiceUnavailable()
            : Problems.InternalError();
        await problem.ExecuteAsync(httpContext);
        return true;
    }

    [LoggerMessage(LogLevel.Error, "Request {Method} {Path} failed unexpectedly")]
    private partial void LogFailure(Exception exception, string method, string path);
}
