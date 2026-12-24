using Ledger.Domain;

namespace Ledger.Api;

public sealed record LedgerResponse(string Currency, long BookedMinor, long ReservedMinor, long AvailableMinor)
{
    public static LedgerResponse From(LedgerAccount account) =>
        new("EUR", account.Booked.Minor, account.Reserved.Minor, account.Available.Minor);
}

public sealed record TransactionResponse(string Reference, long AmountMinor, string Status)
{
    public static TransactionResponse From(Suspense suspense) =>
        new(suspense.Reference.Value, suspense.Amount.Minor, suspense.Status.ToString());
}
