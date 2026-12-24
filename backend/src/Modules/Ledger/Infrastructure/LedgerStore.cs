using System.Data;
using Ledger.Application;
using Ledger.Domain;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure;

internal sealed class LedgerStore(LedgerDbContext context) : ILedgerStore
{
    public Task<T> ExecuteExclusiveAsync<T>(
        Func<LedgerAccount, Task<T>> operation,
        CancellationToken cancellationToken) =>
        context.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            context.ChangeTracker.Clear();
            await using var transaction = await context.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted, cancellationToken);

            var account = await LockAccountAsync(cancellationToken);
            var result = await operation(account);

            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(CancellationToken.None);
            return result;
        });

    public Task<Suspense?> FindSuspenseAsync(TransactionReference reference, CancellationToken cancellationToken) =>
        context.Suspenses.SingleOrDefaultAsync(suspense => suspense.Reference == reference, cancellationToken);

    public void Add(Suspense suspense) => context.Suspenses.Add(suspense);

    public Task<LedgerAccount> GetAccountAsync(CancellationToken cancellationToken) =>
        context.Accounts.AsNoTracking().SingleAsync(cancellationToken);

    public async Task<IReadOnlyList<Suspense>> ListSuspensesAsync(CancellationToken cancellationToken) =>
        await context.Suspenses
            .AsNoTracking()
            .OrderByDescending(suspense => EF.Property<long>(suspense, SuspenseConfiguration.Sequence))
            .ToListAsync(cancellationToken);

    private async Task<LedgerAccount> LockAccountAsync(CancellationToken cancellationToken)
    {
        var accounts = await context.Accounts
            .FromSql($"SELECT * FROM ledger.accounts FOR UPDATE")
            .ToListAsync(cancellationToken);

        return accounts.Single();
    }
}
