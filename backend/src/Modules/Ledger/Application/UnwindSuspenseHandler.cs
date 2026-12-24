using Ledger.Domain;

namespace Ledger.Application;

public sealed class UnwindSuspenseHandler(LedgerOperationRunner runner, ILedgerStore store, TimeProvider timeProvider)
{
    public Task<Result<CompletedOperation>> HandleAsync(
        TransactionReference reference,
        CancellationToken cancellationToken) =>
        runner.RunAsync(
            "unwind",
            reference,
            requestedAmount: null,
            account => SuspenseFinalizer.FinalizeAsync(
                store,
                reference,
                suspense => account.Unwind(suspense, timeProvider.GetUtcNow()),
                cancellationToken),
            cancellationToken);
}
