namespace Ledger.Domain;

public readonly record struct Money
{
    private Money(long minor) => Minor = minor;

    public static Money Zero => default;

    public long Minor { get; }

    public static Money FromMinor(long minor)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(minor);
        return new Money(minor);
    }

    public static Money operator +(Money left, Money right) => FromMinor(checked(left.Minor + right.Minor));

    public static Money operator -(Money left, Money right) => FromMinor(left.Minor - right.Minor);

    public static bool operator >(Money left, Money right) => left.Minor > right.Minor;

    public static bool operator <(Money left, Money right) => left.Minor < right.Minor;
}
