using System.Text.Json;
using Microsoft.AspNetCore.Http.HttpResults;
using VinylTracker.Application;

namespace VinylTracker.Api;

internal static class RecordEndpoints
{
    public static IEndpointRouteBuilder MapRecordEndpoints(this IEndpointRouteBuilder app)
    {
        var records = app.MapGroup("/api/records");
        records.MapGet("/", ListAsync);
        records.MapPost("/", AddAsync);
        return app;
    }

    private static async Task<Ok<RecordResponse[]>> ListAsync(
        ListRecords listRecords, CancellationToken cancellationToken)
    {
        var records = await listRecords.ExecuteAsync(cancellationToken);
        return TypedResults.Ok(records.Select(RecordResponse.From).ToArray());
    }

    private static async Task<Results<Created<RecordResponse>, ValidationProblem, ProblemHttpResult>> AddAsync(
        JsonElement body, AddRecord addRecord, TimeProvider clock, CancellationToken cancellationToken)
    {
        if (body.ValueKind != JsonValueKind.Object)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "The request body must be a JSON object.");
        }

        var (input, inputErrors) = CreateRecordRequest.Read(body, clock);
        var result = await addRecord.ExecuteAsync(input, inputErrors, cancellationToken);
        return result.Value is { } record
            ? TypedResults.Created((string?)null, RecordResponse.From(record)) // no single-record endpoint yet, so no Location
            : TypedResults.ValidationProblem(result.Errors);
    }
}
