namespace Ledger.Domain;

public sealed class LedgerAccount
{
    private LedgerAccount(Money booked, Money reserved)
    {
        Booked = booked;
        Reserved = reserved;
    }

    public Money Booked { get; private set; }

    public Money Reserved { get; private set; }

    public Money Available => Booked - Reserved;

    public static LedgerAccount Open(Money openingBalance) => new(openingBalance, Money.Zero);

    public Result<Suspense> Reserve(TransactionReference reference, Money amount, DateTimeOffset now)
    {
        if (amount == Money.Zero)
        {
            return LedgerError.InvalidAmount;
        }

        if (amount > Available)
        {
            return LedgerError.InsufficientFunds;
        }

        Reserved += amount;
        return new Suspense(reference, amount, now);
    }

    public Result<Transition> Commit(Suspense suspense, DateTimeOffset now)
    {
        var result = suspense.TransitionTo(SuspenseStatus.Committed, now);

        if (result is { IsSuccess: true, Value: Transition.Applied })
        {
            Reserved -= suspense.Amount;
            Booked -= suspense.Amount;
        }

        return result;
    }

    public Result<Transition> Unwind(Suspense suspense, DateTimeOffset now)
    {
        var result = suspense.TransitionTo(SuspenseStatus.Unwound, now);

        if (result is { IsSuccess: true, Value: Transition.Applied })
        {
            Reserved -= suspense.Amount;
        }

        return result;
    }
}
