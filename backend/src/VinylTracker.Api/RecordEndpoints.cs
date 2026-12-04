using Microsoft.AspNetCore.Http.HttpResults;
using VinylTracker.Application;

namespace VinylTracker.Api;

internal static class RecordEndpoints
{
    public static IEndpointRouteBuilder MapRecordEndpoints(this IEndpointRouteBuilder app)
    {
        var records = app.MapGroup("/api/records");
        records.MapPost("/", AddAsync);
        return app;
    }

    private static async Task<Results<Created<RecordResponse>, ValidationProblem>> AddAsync(
        CreateRecordRequest request, AddRecord addRecord, CancellationToken cancellationToken)
    {
        var result = await addRecord.ExecuteAsync(request.ToInput(), cancellationToken);
        return result.Value is { } record
            ? TypedResults.Created((string?)null, RecordResponse.From(record)) // no single-record endpoint yet, so no Location
            : TypedResults.ValidationProblem(result.Errors);
    }
}
