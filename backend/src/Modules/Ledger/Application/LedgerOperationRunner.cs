using Ledger.Domain;
using Microsoft.Extensions.Logging;

namespace Ledger.Application;

public sealed partial class LedgerOperationRunner(ILedgerStore store, ILogger<LedgerOperationRunner> logger)
{
    public async Task<Result<CompletedOperation>> RunAsync(
        string operation,
        TransactionReference reference,
        Money? requestedAmount,
        Func<LedgerAccount, Task<Result<CompletedOperation>>> execute,
        CancellationToken cancellationToken)
    {
        var (result, booked, reserved, available) = await store.ExecuteExclusiveAsync(
            async account =>
            {
                var outcome = await execute(account);
                return (outcome, account.Booked, account.Reserved, account.Available);
            },
            cancellationToken);

        if (result.Error is { } error)
        {
            LogRejected(operation, reference.Value, requestedAmount?.Minor, error, booked.Minor, reserved.Minor, available.Minor);
        }
        else
        {
            var outcome = result.Value.IsReplay ? "replayed" : "applied";
            LogCompleted(operation, outcome, reference.Value, result.Value.Suspense.Amount.Minor, booked.Minor, reserved.Minor, available.Minor);
        }

        return result;
    }

    [LoggerMessage(LogLevel.Information, "Ledger operation {Operation} {Outcome}: reference {Reference}, amount {AmountMinor}, booked {BookedMinor}, reserved {ReservedMinor}, available {AvailableMinor}")]
    private partial void LogCompleted(
        string operation, string outcome, string reference, long amountMinor, long bookedMinor, long reservedMinor, long availableMinor);

    [LoggerMessage(LogLevel.Warning, "Ledger operation {Operation} rejected: reference {Reference}, amount {AmountMinor}, reason {Reason}, booked {BookedMinor}, reserved {ReservedMinor}, available {AvailableMinor}")]
    private partial void LogRejected(
        string operation, string reference, long? amountMinor, LedgerError reason, long bookedMinor, long reservedMinor, long availableMinor);
}
