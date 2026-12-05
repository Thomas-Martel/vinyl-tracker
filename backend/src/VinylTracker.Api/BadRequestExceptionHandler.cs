using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace VinylTracker.Api;

/// <summary>
/// Turns request-binding failures (a body that is not valid JSON, an unsupported content type)
/// into problem details with the failure's status code. Values of the wrong JSON type are not
/// binding failures: <see cref="CreateRecordRequest"/> reports them as field errors.
/// </summary>
internal sealed class BadRequestExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not BadHttpRequestException badRequest)
        {
            return false;
        }

        httpContext.Response.StatusCode = badRequest.StatusCode;
        return await problemDetails.TryWriteAsync(new()
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails { Status = badRequest.StatusCode },
            Exception = exception,
        });
    }
}
