using Ledger.Domain;

namespace Ledger.Application;

public sealed class ListSuspensesHandler(ILedgerStore store)
{
    public Task<IReadOnlyList<Suspense>> HandleAsync(CancellationToken cancellationToken) =>
        store.ListSuspensesAsync(cancellationToken);
}
