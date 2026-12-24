using Ledger.Domain;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Ledger.Infrastructure;

internal sealed class MoneyConverter() : ValueConverter<Money, long>(money => money.Minor, minor => Money.FromMinor(minor));

internal sealed class TransactionReferenceConverter() : ValueConverter<TransactionReference, string>(
    reference => reference.Value,
    value => Parse(value))
{
    private static TransactionReference Parse(string value) =>
        TransactionReference.TryCreate(value, out var reference)
            ? reference
            : throw new InvalidOperationException("The stored transaction reference is invalid.");
}
