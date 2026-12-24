using System.Net;

namespace Ledger.IntegrationTests;

public class CreateSuspenseTests : LedgerFixture
{
    [Fact]
    public async Task Creating_a_suspense_reserves_funds()
    {
        var response = await CreateAsync("TX-001", 20_000);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(new TransactionDto("TX-001", 20_000, "Suspense"), await ReadTransactionAsync(response));
        await AssertLedgerAsync(100_000, 20_000, 80_000);
    }

    [Fact]
    public async Task Replaying_a_creation_returns_the_existing_transaction_without_effect()
    {
        await CreateAsync("TX-001", 20_000);

        var response = await CreateAsync("TX-001", 20_000);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new TransactionDto("TX-001", 20_000, "Suspense"), await ReadTransactionAsync(response));
        await AssertLedgerAsync(100_000, 20_000, 80_000);
        Assert.Single(await GetTransactionsAsync());
    }

    [Fact]
    public async Task Replaying_a_creation_after_commit_returns_the_final_state()
    {
        await CreateAsync("TX-001", 100_000);
        await CommitAsync("TX-001");

        var response = await CreateAsync("TX-001", 100_000);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Committed", (await ReadTransactionAsync(response)).Status);
        await AssertLedgerAsync(0, 0, 0);
    }

    [Fact]
    public async Task Replaying_a_creation_after_unwind_returns_the_final_state()
    {
        await CreateAsync("TX-001", 20_000);
        await UnwindAsync("TX-001");

        var response = await CreateAsync("TX-001", 20_000);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Unwound", (await ReadTransactionAsync(response)).Status);
        await AssertLedgerAsync(100_000, 0, 100_000);
    }

    [Theory]
    [InlineData(20_001)]
    [InlineData(500_000)]
    public async Task Reusing_a_reference_with_a_different_amount_is_rejected(long amount)
    {
        await CreateAsync("TX-001", 20_000);

        await AssertProblemAsync(await CreateAsync("TX-001", amount), 409, "reference_conflict");

        await AssertLedgerAsync(100_000, 20_000, 80_000);
    }

    [Theory]
    [InlineData(100_001)]
    [InlineData(long.MaxValue)]
    public async Task Exceeding_available_funds_is_rejected_and_not_recorded(long amount)
    {
        await AssertProblemAsync(await CreateAsync("TX-001", amount), 409, "insufficient_funds");

        await AssertLedgerAsync(100_000, 0, 100_000);
        Assert.Empty(await GetTransactionsAsync());
    }

    [Fact]
    public async Task A_rejected_reference_can_be_used_later()
    {
        await CreateAsync("TX-001", 100_001);

        Assert.Equal(HttpStatusCode.Created, (await CreateAsync("TX-001", 100_000)).StatusCode);
        await AssertLedgerAsync(100_000, 100_000, 0);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{"amountMinor":100}""")]
    [InlineData("""{"reference":null,"amountMinor":100}""")]
    [InlineData("""{"reference":1,"amountMinor":100}""")]
    [InlineData("""{"reference":"","amountMinor":100}""")]
    [InlineData("""{"reference":"   ","amountMinor":100}""")]
    [InlineData("""{"reference":"TX/1","amountMinor":100}""")]
    [InlineData("""{"reference":"\ud800","amountMinor":100}""")]
    [InlineData("""{"reference":"TX-1"}""")]
    [InlineData("""{"reference":"TX-1","amountMinor":null}""")]
    [InlineData("""{"reference":"TX-1","amountMinor":0}""")]
    [InlineData("""{"reference":"TX-1","amountMinor":-1}""")]
    [InlineData("""{"reference":"TX-1","amountMinor":1.5}""")]
    [InlineData("""{"reference":"TX-1","amountMinor":"100"}""")]
    [InlineData("""{"reference":"TX-1","amountMinor":true}""")]
    [InlineData("""{"reference":"TX-1","amountMinor":9223372036854775808}""")]
    [InlineData("""{"reference":"TX-1","amountMinor":100,"amountMinor":200}""")]
    public async Task Invalid_input_is_rejected_without_effect(string body)
    {
        await AssertProblemAsync(await PostRawAsync(body), 400, "invalid_request");

        await AssertLedgerAsync(100_000, 0, 100_000);
        Assert.Empty(await GetTransactionsAsync());
    }

    [Fact]
    public async Task An_unsupported_content_type_is_rejected() =>
        await AssertProblemAsync(
            await PostRawAsync("""{"reference":"TX-1","amountMinor":100}""", "text/plain"), 400, "invalid_request");
}
