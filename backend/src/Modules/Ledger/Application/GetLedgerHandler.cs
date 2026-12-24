using Ledger.Domain;

namespace Ledger.Application;

public sealed class GetLedgerHandler(ILedgerStore store)
{
    public Task<LedgerAccount> HandleAsync(CancellationToken cancellationToken) =>
        store.GetAccountAsync(cancellationToken);
}
