using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Ledger.IntegrationTests;

public abstract class LedgerFixture : IAsyncLifetime
{
    private static readonly string ServerConnectionString =
        Environment.GetEnvironmentVariable("LEDGER_TEST_DATABASE")
        ?? "Host=127.0.0.1;Port=55432;Username=postgres;Password=postgres;Timeout=5";

    private readonly string _databaseName = $"ledger_test_{Guid.NewGuid():N}";
    private WebApplicationFactory<Program>? _application;

    protected HttpClient Client { get; private set; } = null!;

    protected ConcurrentQueue<string> Logs { get; } = new();

    protected string ConnectionString =>
        new NpgsqlConnectionStringBuilder(ServerConnectionString) { Database = _databaseName }.ConnectionString;

    public async Task InitializeAsync()
    {
        await ExecuteAsync(ServerConnectionString, $"CREATE DATABASE {_databaseName}");
        StartApplication();
    }

    public async Task DisposeAsync()
    {
        await StopApplicationAsync();
        await ExecuteAsync(ServerConnectionString, $"DROP DATABASE IF EXISTS {_databaseName} WITH (FORCE)");
    }

    protected async Task RestartApplicationAsync()
    {
        await StopApplicationAsync();
        StartApplication();
    }

    protected Task ExecuteSqlAsync(string sql) => ExecuteAsync(ConnectionString, sql);

    protected Task<HttpResponseMessage> CreateAsync(string reference, long amountMinor) =>
        Client.PostAsJsonAsync("/api/suspenses", new { reference, amountMinor });

    protected Task<HttpResponseMessage> PostRawAsync(string body, string contentType = "application/json") =>
        Client.PostAsync("/api/suspenses", new StringContent(body, Encoding.UTF8, contentType));

    protected Task<HttpResponseMessage> CommitAsync(string reference) =>
        Client.PostAsync($"/api/suspenses/{reference}/commit", null);

    protected Task<HttpResponseMessage> UnwindAsync(string reference) =>
        Client.PostAsync($"/api/suspenses/{reference}/unwind", null);

    protected async Task<TransactionDto[]> GetTransactionsAsync() =>
        (await Client.GetFromJsonAsync<TransactionDto[]>("/api/suspenses"))!;

    protected async Task AssertLedgerAsync(long booked, long reserved, long available) =>
        Assert.Equal(
            new LedgerDto("EUR", booked, reserved, available),
            await Client.GetFromJsonAsync<LedgerDto>("/api/ledger"));

    protected static async Task<TransactionDto> ReadTransactionAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<TransactionDto>())!;

    protected static async Task AssertProblemAsync(HttpResponseMessage response, int status, string code)
    {
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDto>();
        Assert.Equal(code, problem!.Code);
        Assert.False(string.IsNullOrWhiteSpace(problem.Detail));
    }

    private void StartApplication()
    {
        _application = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("ConnectionStrings:Ledger", ConnectionString);
            builder.ConfigureServices(services =>
                services.AddSingleton<ILoggerProvider>(new QueueLoggerProvider(Logs)));
        });
        Client = _application.CreateClient();
    }

    private async Task StopApplicationAsync()
    {
        if (_application is not null)
        {
            await _application.DisposeAsync();
        }
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(
            new NpgsqlConnectionStringBuilder(connectionString) { Pooling = false }.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    protected sealed record LedgerDto(string Currency, long BookedMinor, long ReservedMinor, long AvailableMinor);

    protected sealed record TransactionDto(string Reference, long AmountMinor, string Status);

    private sealed record ProblemDto(string Code, string Detail);

    private sealed class QueueLoggerProvider(ConcurrentQueue<string> logs) : ILoggerProvider, ILogger
    {
        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) => logs.Enqueue(formatter(state, exception));

        public void Dispose()
        {
        }
    }
}
