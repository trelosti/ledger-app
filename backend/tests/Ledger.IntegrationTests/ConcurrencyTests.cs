using System.Net;

namespace Ledger.IntegrationTests;

public class ConcurrencyTests : LedgerFixture
{
    private const int Clients = 10;

    [Fact]
    public async Task Identical_creations_reserve_funds_once()
    {
        var responses = await Task.WhenAll(Enumerable.Range(0, Clients).Select(_ => CreateAsync("TX-001", 20_000)));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Equal(Clients - 1, responses.Count(response => response.StatusCode == HttpStatusCode.OK));
        await AssertLedgerAsync(100_000, 20_000, 80_000);
        Assert.Single(await GetTransactionsAsync());
    }

    [Fact]
    public async Task Competing_reservations_never_exceed_available_funds()
    {
        var responses = await Task.WhenAll(
            Enumerable.Range(0, Clients).Select(index => CreateAsync($"TX-{index}", 30_000)));

        Assert.Equal(3, responses.Count(response => response.StatusCode == HttpStatusCode.Created));
        Assert.Equal(Clients - 3, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        await AssertLedgerAsync(100_000, 90_000, 10_000);
        Assert.Equal(3, (await GetTransactionsAsync()).Length);
    }

    [Fact]
    public async Task Conflicting_amounts_for_one_reference_record_a_single_winner()
    {
        var responses = await Task.WhenAll(
            Enumerable.Range(1, Clients).Select(index => CreateAsync("TX-001", index * 100)));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Equal(Clients - 1, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        var winner = Assert.Single(await GetTransactionsAsync());
        await AssertLedgerAsync(100_000, winner.AmountMinor, 100_000 - winner.AmountMinor);
    }

    [Fact]
    public async Task Competing_commit_and_unwind_have_exactly_one_winning_action()
    {
        long committed = 0;

        for (var round = 0; round < 10; round++)
        {
            var reference = $"TX-{round}";
            await CreateAsync(reference, 1_000);

            var commits = Enumerable.Range(0, Clients / 2).Select(_ => CommitAsync(reference)).ToArray();
            var unwinds = Enumerable.Range(0, Clients / 2).Select(_ => UnwindAsync(reference)).ToArray();
            await Task.WhenAll(commits.Concat(unwinds));

            var status = (await GetTransactionsAsync()).Single(transaction => transaction.Reference == reference).Status;
            var (winners, losers) = status == "Committed" ? (commits, unwinds) : (unwinds, commits);
            Assert.All(winners, response => Assert.Equal(HttpStatusCode.OK, response.Result.StatusCode));
            Assert.All(losers, response => Assert.Equal(HttpStatusCode.Conflict, response.Result.StatusCode));
            committed += status == "Committed" ? 1_000 : 0;
        }

        await AssertLedgerAsync(100_000 - committed, 0, 100_000 - committed);
    }
}
