using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VinylTracker.Domain;

namespace VinylTracker.Api;

/// <summary>
/// Turns request-binding failures (malformed JSON, a value of the wrong JSON type, an unsupported
/// content type) into problem details with the failure's status code. When a value has the wrong
/// type, <c>errors</c> names its property, as validation errors do.
/// </summary>
internal sealed class BadRequestExceptionHandler(IProblemDetailsService problemDetails, TimeProvider clock)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not BadHttpRequestException badRequest)
        {
            return false;
        }

        httpContext.Response.StatusCode = badRequest.StatusCode;
        var details = WrongTypeProperty(badRequest) is { } property
            ? new HttpValidationProblemDetails(
                new Dictionary<string, string[]> { [property] = [WrongTypeMessage(property)] })
            : new ProblemDetails();
        details.Status = badRequest.StatusCode;

        return await problemDetails.TryWriteAsync(new()
        {
            HttpContext = httpContext,
            ProblemDetails = details,
            Exception = exception,
        });
    }

    /// <summary>
    /// The top-level property whose value could not be converted, e.g. <c>year</c> for
    /// <c>"year": "late 60s"</c>. Syntax errors wrap the JSON reader's own exception and name no property.
    /// </summary>
    private static string? WrongTypeProperty(BadHttpRequestException exception) =>
        exception.InnerException is JsonException { InnerException: not JsonException, Path: ['$', '.', .. var path] }
            ? path.Split('.', '[')[0]
            : null;

    private string WrongTypeMessage(string property) =>
        property.Equals("year", StringComparison.OrdinalIgnoreCase)
            ? Record.YearRangeMessage(clock)
            : "The value has the wrong type.";
}
