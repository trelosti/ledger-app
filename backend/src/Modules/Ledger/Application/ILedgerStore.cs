using Ledger.Domain;

namespace Ledger.Application;

public interface ILedgerStore
{
    Task<T> ExecuteExclusiveAsync<T>(Func<LedgerAccount, Task<T>> operation, CancellationToken cancellationToken);

    Task<Suspense?> FindSuspenseAsync(TransactionReference reference, CancellationToken cancellationToken);

    void Add(Suspense suspense);

    Task<LedgerAccount> GetAccountAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<Suspense>> ListSuspensesAsync(CancellationToken cancellationToken);
}
