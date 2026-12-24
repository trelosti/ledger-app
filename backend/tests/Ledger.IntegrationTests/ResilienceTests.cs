using System.Net;

namespace Ledger.IntegrationTests;

public class ResilienceTests : LedgerFixture
{
    [Fact]
    public async Task State_survives_an_application_restart()
    {
        await CreateAsync("TX-001", 20_000);
        await CreateAsync("TX-002", 10_000);
        await CommitAsync("TX-001");

        await RestartApplicationAsync();

        await AssertLedgerAsync(80_000, 10_000, 70_000);
        Assert.Equal(
            [new TransactionDto("TX-002", 10_000, "Suspense"), new TransactionDto("TX-001", 20_000, "Committed")],
            await GetTransactionsAsync());
        Assert.Equal(HttpStatusCode.OK, (await CreateAsync("TX-001", 20_000)).StatusCode);
    }

    [Fact]
    public async Task A_failed_write_leaves_the_state_unchanged_and_hides_internal_details()
    {
        await CreateAsync("TX-001", 20_000);
        await ExecuteSqlAsync("ALTER TABLE ledger.suspenses ADD CONSTRAINT ck_secret CHECK (status <> 'Committed')");

        var response = await CommitAsync("TX-001");

        await AssertProblemAsync(response, 500, "internal_error");
        Assert.DoesNotContain("ck_secret", await response.Content.ReadAsStringAsync());
        await AssertLedgerAsync(100_000, 20_000, 80_000);
        Assert.Equal("Suspense", Assert.Single(await GetTransactionsAsync()).Status);

        await ExecuteSqlAsync("ALTER TABLE ledger.suspenses DROP CONSTRAINT ck_secret");
        Assert.Equal(HttpStatusCode.OK, (await CommitAsync("TX-001")).StatusCode);
        await AssertLedgerAsync(80_000, 0, 80_000);
    }

    [Fact]
    public async Task Dropped_database_connections_are_recovered_transparently()
    {
        await CreateAsync("TX-001", 20_000);
        await ExecuteSqlAsync(
            "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = current_database() AND pid <> pg_backend_pid()");

        Assert.Equal(HttpStatusCode.OK, (await CommitAsync("TX-001")).StatusCode);
        await AssertLedgerAsync(80_000, 0, 80_000);
    }
}
