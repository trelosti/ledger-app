namespace Ledger.IntegrationTests;

public class LedgerQueryTests : LedgerFixture
{
    [Fact]
    public async Task A_fresh_installation_starts_with_one_thousand_euros() =>
        await AssertLedgerAsync(100_000, 0, 100_000);

    [Fact]
    public async Task A_fresh_installation_has_no_transactions() =>
        Assert.Empty(await GetTransactionsAsync());

    [Fact]
    public async Task Transactions_are_listed_newest_first()
    {
        await CreateAsync("TX-B", 100);
        await CreateAsync("TX-A", 200);
        await CommitAsync("TX-B");

        Assert.Equal(
            [new TransactionDto("TX-A", 200, "Suspense"), new TransactionDto("TX-B", 100, "Committed")],
            await GetTransactionsAsync());
    }
}
