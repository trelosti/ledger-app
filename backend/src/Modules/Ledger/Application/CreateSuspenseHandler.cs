using Ledger.Domain;

namespace Ledger.Application;

public sealed class CreateSuspenseHandler(
    LedgerOperationRunner runner,
    ILedgerStore store,
    TimeProvider timeProvider)
{
    public Task<Result<CompletedOperation>> HandleAsync(
        TransactionReference reference,
        Money amount,
        CancellationToken cancellationToken) =>
        runner.RunAsync(
            "create",
            reference,
            amount,
            account => CreateAsync(account, reference, amount, cancellationToken),
            cancellationToken);

    private async Task<Result<CompletedOperation>> CreateAsync(
        LedgerAccount account,
        TransactionReference reference,
        Money amount,
        CancellationToken cancellationToken)
    {
        var existing = await store.FindSuspenseAsync(reference, cancellationToken);

        if (existing is not null)
        {
            return existing.Amount == amount
                ? new CompletedOperation(existing, IsReplay: true)
                : LedgerError.ReferenceConflict;
        }

        var reservation = account.Reserve(reference, amount, timeProvider.GetUtcNow());

        if (reservation.Error is { } error)
        {
            return error;
        }

        store.Add(reservation.Value);
        return new CompletedOperation(reservation.Value, IsReplay: false);
    }
}
