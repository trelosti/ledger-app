using Ledger.Domain;
using Microsoft.AspNetCore.Http;

namespace Ledger.Api;

internal static class Problems
{
    public static IResult InvalidRequest(string detail) =>
        Create(StatusCodes.Status400BadRequest, "invalid_request", detail);

    public static IResult From(LedgerError error) => error switch
    {
        LedgerError.InvalidAmount => InvalidRequest("The amount must be greater than zero."),
        LedgerError.InsufficientFunds => Create(
            StatusCodes.Status409Conflict, "insufficient_funds", "The amount exceeds the available balance."),
        LedgerError.ReferenceConflict => Create(
            StatusCodes.Status409Conflict, "reference_conflict", "The reference is already used with a different amount."),
        LedgerError.IncompatibleState => Create(
            StatusCodes.Status409Conflict, "incompatible_state", "The transaction has already been finalized differently."),
        LedgerError.UnknownReference => Create(
            StatusCodes.Status404NotFound, "unknown_reference", "No transaction exists with this reference."),
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, null)
    };

    public static IResult ServiceUnavailable() => Create(
        StatusCodes.Status503ServiceUnavailable, "service_unavailable", "The ledger is temporarily unavailable. The request can be repeated safely.");

    public static IResult InternalError() => Create(
        StatusCodes.Status500InternalServerError, "internal_error", "An unexpected error occurred. The request can be repeated safely.");

    private static IResult Create(int status, string code, string detail) =>
        Results.Problem(detail, statusCode: status, extensions: new Dictionary<string, object?> { ["code"] = code });
}
