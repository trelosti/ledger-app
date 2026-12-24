using Ledger.Domain;

namespace Ledger.UnitTests;

public class LedgerAccountTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private readonly LedgerAccount _account = LedgerAccount.Open(Money.FromMinor(100_000));

    [Fact]
    public void New_account_has_the_whole_opening_balance_available() => AssertBalances(100_000, 0, 100_000);

    [Fact]
    public void Reserving_moves_funds_from_available_to_reserved()
    {
        var suspense = Reserve("TX-001", 20_000);

        Assert.Equal(SuspenseStatus.Suspense, suspense.Status);
        Assert.Equal(20_000, suspense.Amount.Minor);
        AssertBalances(100_000, 20_000, 80_000);
    }

    [Fact]
    public void The_entire_available_balance_can_be_reserved()
    {
        Reserve("TX-001", 100_000);

        AssertBalances(100_000, 100_000, 0);
    }

    [Fact]
    public void Reserving_more_than_available_is_rejected_without_effect()
    {
        Reserve("TX-001", 60_000);

        var result = _account.Reserve(Reference("TX-002"), Money.FromMinor(40_001), Now);

        Assert.Equal(LedgerError.InsufficientFunds, result.Error);
        AssertBalances(100_000, 60_000, 40_000);
    }

    [Fact]
    public void Reserving_the_largest_representable_amount_is_rejected()
    {
        Reserve("TX-001", 1);

        var result = _account.Reserve(Reference("TX-002"), Money.FromMinor(long.MaxValue), Now);

        Assert.Equal(LedgerError.InsufficientFunds, result.Error);
    }

    [Fact]
    public void Reserving_zero_is_rejected()
    {
        var result = _account.Reserve(Reference("TX-001"), Money.Zero, Now);

        Assert.Equal(LedgerError.InvalidAmount, result.Error);
    }

    [Fact]
    public void Committing_reduces_booked_and_reserved()
    {
        var suspense = Reserve("TX-001", 20_000);

        var result = _account.Commit(suspense, Now.AddMinutes(1));

        Assert.Equal(Transition.Applied, result.Value);
        Assert.Equal(SuspenseStatus.Committed, suspense.Status);
        Assert.Equal(Now.AddMinutes(1), suspense.FinalizedAt);
        AssertBalances(80_000, 0, 80_000);
    }

    [Fact]
    public void Unwinding_restores_available()
    {
        var suspense = Reserve("TX-001", 20_000);

        var result = _account.Unwind(suspense, Now.AddMinutes(1));

        Assert.Equal(Transition.Applied, result.Value);
        Assert.Equal(SuspenseStatus.Unwound, suspense.Status);
        AssertBalances(100_000, 0, 100_000);
    }

    [Fact]
    public void Repeating_a_commit_has_no_further_effect()
    {
        var suspense = Reserve("TX-001", 20_000);
        Reserve("TX-002", 30_000);
        _account.Commit(suspense, Now);

        var result = _account.Commit(suspense, Now.AddMinutes(5));

        Assert.Equal(Transition.Replayed, result.Value);
        Assert.Equal(Now, suspense.FinalizedAt);
        AssertBalances(80_000, 30_000, 50_000);
    }

    [Fact]
    public void Repeating_an_unwind_has_no_further_effect()
    {
        var suspense = Reserve("TX-001", 20_000);
        Reserve("TX-002", 30_000);
        _account.Unwind(suspense, Now);

        var result = _account.Unwind(suspense, Now);

        Assert.Equal(Transition.Replayed, result.Value);
        AssertBalances(100_000, 30_000, 70_000);
    }

    [Fact]
    public void An_unwound_suspense_cannot_be_committed()
    {
        var suspense = Reserve("TX-001", 20_000);
        _account.Unwind(suspense, Now);

        var result = _account.Commit(suspense, Now);

        Assert.Equal(LedgerError.IncompatibleState, result.Error);
        Assert.Equal(SuspenseStatus.Unwound, suspense.Status);
        AssertBalances(100_000, 0, 100_000);
    }

    [Fact]
    public void A_committed_suspense_cannot_be_unwound()
    {
        var suspense = Reserve("TX-001", 20_000);
        _account.Commit(suspense, Now);

        var result = _account.Unwind(suspense, Now);

        Assert.Equal(LedgerError.IncompatibleState, result.Error);
        Assert.Equal(SuspenseStatus.Committed, suspense.Status);
        AssertBalances(80_000, 0, 80_000);
    }

    private Suspense Reserve(string reference, long minor)
    {
        var result = _account.Reserve(Reference(reference), Money.FromMinor(minor), Now);
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    private static TransactionReference Reference(string value)
    {
        Assert.True(TransactionReference.TryCreate(value, out var reference));
        return reference;
    }

    private void AssertBalances(long booked, long reserved, long available) =>
        Assert.Equal((booked, reserved, available), (_account.Booked.Minor, _account.Reserved.Minor, _account.Available.Minor));
}
