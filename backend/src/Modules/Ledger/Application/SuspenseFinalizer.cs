using Ledger.Domain;

namespace Ledger.Application;

internal static class SuspenseFinalizer
{
    public static async Task<Result<CompletedOperation>> FinalizeAsync(
        ILedgerStore store,
        TransactionReference reference,
        Func<Suspense, Result<Transition>> transition,
        CancellationToken cancellationToken)
    {
        var suspense = await store.FindSuspenseAsync(reference, cancellationToken);

        if (suspense is null)
        {
            return LedgerError.UnknownReference;
        }

        var result = transition(suspense);

        return result.Error is { } error
            ? error
            : new CompletedOperation(suspense, result.Value == Transition.Replayed);
    }
}
