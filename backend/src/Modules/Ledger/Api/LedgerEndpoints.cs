using Ledger.Application;
using Ledger.Domain;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;

namespace Ledger.Api;

public static partial class LedgerEndpoints
{
    public static IEndpointRouteBuilder MapLedgerEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var api = endpoints.MapGroup("/api");
        api.MapGet("/ledger", GetLedgerAsync);
        api.MapGet("/suspenses", ListSuspensesAsync);
        api.MapPost("/suspenses", CreateSuspenseAsync);
        api.MapPost("/suspenses/{reference}/commit", (string reference, CommitSuspenseHandler handler, ILogger<LedgerModule> logger, CancellationToken cancellationToken) =>
            FinalizeAsync("commit", reference, handler.HandleAsync, logger, cancellationToken));
        api.MapPost("/suspenses/{reference}/unwind", (string reference, UnwindSuspenseHandler handler, ILogger<LedgerModule> logger, CancellationToken cancellationToken) =>
            FinalizeAsync("unwind", reference, handler.HandleAsync, logger, cancellationToken));
        return endpoints;
    }

    private static async Task<IResult> GetLedgerAsync(GetLedgerHandler handler, CancellationToken cancellationToken) =>
        Results.Ok(LedgerResponse.From(await handler.HandleAsync(cancellationToken)));

    private static async Task<IResult> ListSuspensesAsync(ListSuspensesHandler handler, CancellationToken cancellationToken) =>
        Results.Ok((await handler.HandleAsync(cancellationToken)).Select(TransactionResponse.From));

    private static async Task<IResult> CreateSuspenseAsync(
        HttpRequest httpRequest,
        CreateSuspenseHandler handler,
        ILogger<LedgerModule> logger,
        CancellationToken cancellationToken)
    {
        var (request, error) = await CreateSuspenseRequest.ReadAsync(httpRequest);

        if (request is null)
        {
            return Reject(logger, "create", error!);
        }

        var result = await handler.HandleAsync(request.Reference, request.Amount, cancellationToken);

        if (result.Error is { } ledgerError)
        {
            return Problems.From(ledgerError);
        }

        var response = TransactionResponse.From(result.Value.Suspense);
        return Results.Json(response, statusCode: result.Value.IsReplay ? StatusCodes.Status200OK : StatusCodes.Status201Created);
    }

    private static async Task<IResult> FinalizeAsync(
        string operation,
        string rawReference,
        Func<TransactionReference, CancellationToken, Task<Result<CompletedOperation>>> handle,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        if (!TransactionReference.TryCreate(rawReference, out var reference))
        {
            return Reject(logger, operation, new InvalidRequest(CreateSuspenseRequest.ReferenceRequirement, rawReference));
        }

        var result = await handle(reference, cancellationToken);

        return result.Error is { } error
            ? Problems.From(error)
            : Results.Ok(TransactionResponse.From(result.Value.Suspense));
    }

    private static IResult Reject(ILogger logger, string operation, InvalidRequest request)
    {
        LogInvalidRequest(logger, operation, request.LoggableReference, request.Detail);
        return Problems.InvalidRequest(request.Detail);
    }

    [LoggerMessage(LogLevel.Warning, "Ledger operation {Operation} rejected: reference {Reference}, reason InvalidRequest, {Detail}")]
    private static partial void LogInvalidRequest(ILogger logger, string operation, string? reference, string detail);
}
