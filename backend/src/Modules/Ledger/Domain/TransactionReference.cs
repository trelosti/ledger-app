using System.Buffers;
using System.Diagnostics.CodeAnalysis;

namespace Ledger.Domain;

public sealed record TransactionReference
{
    public const int MaxLength = 100;

    private static readonly SearchValues<char> AllowedCharacters = SearchValues.Create(
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-._~");

    private TransactionReference(string value) => Value = value;

    public string Value { get; }

    public static bool TryCreate(string? value, [NotNullWhen(true)] out TransactionReference? reference)
    {
        var isValid = value is { Length: > 0 and <= MaxLength }
            && value is not ("." or "..")
            && !value.AsSpan().ContainsAnyExcept(AllowedCharacters);

        reference = isValid ? new TransactionReference(value!) : null;
        return isValid;
    }

    public override string ToString() => Value;
}
