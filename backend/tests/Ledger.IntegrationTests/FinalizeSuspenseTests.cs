using System.Net;

namespace Ledger.IntegrationTests;

public class FinalizeSuspenseTests : LedgerFixture
{
    [Fact]
    public async Task Committing_spends_the_reserved_funds()
    {
        await CreateAsync("TX-001", 20_000);

        var response = await CommitAsync("TX-001");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new TransactionDto("TX-001", 20_000, "Committed"), await ReadTransactionAsync(response));
        await AssertLedgerAsync(80_000, 0, 80_000);
    }

    [Fact]
    public async Task Unwinding_releases_the_reserved_funds()
    {
        await CreateAsync("TX-001", 20_000);

        var response = await UnwindAsync("TX-001");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new TransactionDto("TX-001", 20_000, "Unwound"), await ReadTransactionAsync(response));
        await AssertLedgerAsync(100_000, 0, 100_000);
    }

    [Fact]
    public async Task Repeating_a_commit_succeeds_without_effect()
    {
        await CreateAsync("TX-001", 20_000);
        await CreateAsync("TX-002", 30_000);
        await CommitAsync("TX-001");

        var response = await CommitAsync("TX-001");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Committed", (await ReadTransactionAsync(response)).Status);
        await AssertLedgerAsync(80_000, 30_000, 50_000);
    }

    [Fact]
    public async Task Repeating_an_unwind_succeeds_without_effect()
    {
        await CreateAsync("TX-001", 20_000);
        await CreateAsync("TX-002", 30_000);
        await UnwindAsync("TX-001");

        var response = await UnwindAsync("TX-001");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Unwound", (await ReadTransactionAsync(response)).Status);
        await AssertLedgerAsync(100_000, 30_000, 70_000);
    }

    [Fact]
    public async Task A_committed_suspense_cannot_be_unwound()
    {
        await CreateAsync("TX-001", 20_000);
        await CommitAsync("TX-001");

        await AssertProblemAsync(await UnwindAsync("TX-001"), 409, "incompatible_state");

        await AssertLedgerAsync(80_000, 0, 80_000);
    }

    [Fact]
    public async Task An_unwound_suspense_cannot_be_committed()
    {
        await CreateAsync("TX-001", 20_000);
        await UnwindAsync("TX-001");

        await AssertProblemAsync(await CommitAsync("TX-001"), 409, "incompatible_state");

        await AssertLedgerAsync(100_000, 0, 100_000);
    }

    [Fact]
    public async Task An_unknown_reference_is_not_found()
    {
        await AssertProblemAsync(await CommitAsync("TX-404"), 404, "unknown_reference");
        await AssertProblemAsync(await UnwindAsync("TX-404"), 404, "unknown_reference");
    }

    [Theory]
    [InlineData("%20")]
    [InlineData("TX%2F1")]
    [InlineData("TX%0A")]
    public async Task A_malformed_reference_is_invalid(string reference)
    {
        await AssertProblemAsync(await CommitAsync(reference), 400, "invalid_request");
        await AssertProblemAsync(await UnwindAsync(reference), 400, "invalid_request");
    }
}
