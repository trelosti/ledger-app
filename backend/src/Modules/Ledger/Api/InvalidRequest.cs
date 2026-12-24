using Ledger.Domain;

namespace Ledger.Api;

internal sealed record InvalidRequest(string Detail, string? SubmittedReference = null)
{
    public string? LoggableReference => SubmittedReference is { Length: > TransactionReference.MaxLength }
        ? SubmittedReference[..TransactionReference.MaxLength]
        : SubmittedReference;
}
