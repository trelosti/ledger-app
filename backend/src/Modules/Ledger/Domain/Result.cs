namespace Ledger.Domain;

public sealed record Result<T>
{
    private readonly T? _value;

    private Result(T? value, LedgerError? error)
    {
        _value = value;
        Error = error;
    }

    public LedgerError? Error { get; }

    public bool IsSuccess => Error is null;

    public T Value => IsSuccess ? _value! : throw new InvalidOperationException($"Result failed with {Error}.");

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(LedgerError error) => new(default, error);
}
