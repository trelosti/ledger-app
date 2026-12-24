using Ledger.Domain;

namespace Ledger.UnitTests;

public class ValueObjectTests
{
    [Theory]
    [InlineData("TX-001")]
    [InlineData("a")]
    [InlineData("A.b_c~d-9")]
    public void Url_safe_references_are_accepted_unchanged(string value)
    {
        Assert.True(TransactionReference.TryCreate(value, out var reference));
        Assert.Equal(value, reference.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" TX")]
    [InlineData("TX ")]
    [InlineData("TX/1")]
    [InlineData("TX%201")]
    [InlineData("TX\n")]
    [InlineData("ТХ")]
    [InlineData(".")]
    [InlineData("..")]
    public void Unsafe_references_are_rejected(string? value) =>
        Assert.False(TransactionReference.TryCreate(value, out _));

    [Fact]
    public void Reference_length_is_limited_to_one_hundred()
    {
        Assert.True(TransactionReference.TryCreate(new string('a', 100), out _));
        Assert.False(TransactionReference.TryCreate(new string('a', 101), out _));
    }

    [Fact]
    public void References_are_case_sensitive()
    {
        TransactionReference.TryCreate("tx", out var lower);
        TransactionReference.TryCreate("TX", out var upper);

        Assert.NotEqual(lower, upper);
    }

    [Fact]
    public void Money_cannot_be_negative() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Money.FromMinor(-1));
}
