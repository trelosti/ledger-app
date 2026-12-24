using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;

namespace Ledger.IntegrationTests;

public class LoadTests : LedgerFixture
{
    [Fact]
    public async Task One_thousand_transactions_with_ten_clients_stay_responsive()
    {
        var durations = new ConcurrentBag<TimeSpan>();
        var options = new ParallelOptions { MaxDegreeOfParallelism = 10 };

        await Parallel.ForEachAsync(Enumerable.Range(1, 1_000), options, async (index, _) =>
        {
            await MeasureAsync(() => CreateAsync($"TX-{index}", 100), HttpStatusCode.Created);

            if (index % 10 == 0)
            {
                await MeasureAsync(() => Client.GetAsync("/api/suspenses", CancellationToken.None), HttpStatusCode.OK);
                await MeasureAsync(() => CommitAsync($"TX-{index}"), HttpStatusCode.OK);
            }
        });

        Assert.Equal(1_000, (await GetTransactionsAsync()).Length);
        await AssertLedgerAsync(90_000, 90_000, 0);
        var percentile95 = durations.Order().ElementAt((int)(durations.Count * 0.95));
        Assert.True(percentile95 < TimeSpan.FromSeconds(5), $"95th percentile was {percentile95}.");

        async Task MeasureAsync(Func<Task<HttpResponseMessage>> request, HttpStatusCode expected)
        {
            var stopwatch = Stopwatch.StartNew();
            using var response = await request();
            durations.Add(stopwatch.Elapsed);
            Assert.Equal(expected, response.StatusCode);
        }
    }
}
