namespace Ledger.IntegrationTests;

public class DiagnosticsTests : LedgerFixture
{
    [Fact]
    public async Task Successful_operations_are_logged_with_resulting_balances()
    {
        await CreateAsync("TX-001", 20_000);
        await CreateAsync("TX-001", 20_000);
        await CommitAsync("TX-001");

        AssertLogged("create applied", "TX-001", "20000", "booked 100000", "reserved 20000", "available 80000");
        AssertLogged("create replayed", "TX-001");
        AssertLogged("commit applied", "TX-001", "20000", "booked 80000", "reserved 0", "available 80000");
    }

    [Fact]
    public async Task Rejected_operations_are_logged_with_the_reason()
    {
        await CreateAsync("TX-001", 100_001);
        await UnwindAsync("TX-404");
        await PostRawAsync("{}");
        await CommitAsync("%20");

        AssertLogged("create rejected", "TX-001", "100001", "InsufficientFunds");
        AssertLogged("unwind rejected", "TX-404", "UnknownReference");
        AssertLogged("create rejected", "InvalidRequest");
        AssertLogged("commit rejected", "InvalidRequest");
    }

    [Fact]
    public async Task Invalid_requests_are_logged_with_the_submitted_reference()
    {
        await CreateAsync("TX-ZERO", 0);
        await CreateAsync("TX/SLASH", 100);
        await CommitAsync("TX%20SPACE");
        await UnwindAsync(new string('z', 5_000));

        AssertLogged("create rejected", "TX-ZERO", "InvalidRequest");
        AssertLogged("create rejected", "TX/SLASH", "InvalidRequest");
        AssertLogged("commit rejected", "TX SPACE", "InvalidRequest");
        AssertLogged("unwind rejected", new string('z', 100), "InvalidRequest");
        Assert.DoesNotContain(Logs, entry => entry.Contains(new string('z', 101)));
    }

    private void AssertLogged(params string[] fragments) =>
        Assert.Contains(Logs, entry => fragments.All(entry.Contains));
}
