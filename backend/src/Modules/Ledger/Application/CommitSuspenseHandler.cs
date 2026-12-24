using Ledger.Domain;

namespace Ledger.Application;

public sealed class CommitSuspenseHandler(LedgerOperationRunner runner, ILedgerStore store, TimeProvider timeProvider)
{
    public Task<Result<CompletedOperation>> HandleAsync(
        TransactionReference reference,
        CancellationToken cancellationToken) =>
        runner.RunAsync(
            "commit",
            reference,
            requestedAmount: null,
            account => SuspenseFinalizer.FinalizeAsync(
                store,
                reference,
                suspense => account.Commit(suspense, timeProvider.GetUtcNow()),
                cancellationToken),
            cancellationToken);
}
