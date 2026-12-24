namespace Ledger.Domain;

public sealed class Suspense
{
    internal Suspense(TransactionReference reference, Money amount, DateTimeOffset createdAt)
    {
        Reference = reference;
        Amount = amount;
        CreatedAt = createdAt;
    }

    public TransactionReference Reference { get; private set; }

    public Money Amount { get; private set; }

    public SuspenseStatus Status { get; private set; } = SuspenseStatus.Suspense;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? FinalizedAt { get; private set; }

    internal Result<Transition> TransitionTo(SuspenseStatus target, DateTimeOffset now)
    {
        if (Status == target)
        {
            return Transition.Replayed;
        }

        if (Status != SuspenseStatus.Suspense)
        {
            return LedgerError.IncompatibleState;
        }

        Status = target;
        FinalizedAt = now;
        return Transition.Applied;
    }
}
