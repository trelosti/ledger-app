using Ledger.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ledger.Infrastructure;

public static class InfrastructureServices
{
    public static IServiceCollection AddLedgerInfrastructure(this IServiceCollection services, string connectionString) =>
        services
            .AddDbContext<LedgerDbContext>(options => options.UseLedgerDatabase(connectionString))
            .AddScoped<ILedgerStore, LedgerStore>();

    public static async Task MigrateLedgerDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<LedgerDbContext>().Database.MigrateAsync();
    }

    internal static void UseLedgerDatabase(this DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(connectionString, npgsql => npgsql
            .MigrationsHistoryTable("__ef_migrations_history", LedgerDbContext.Schema)
            .EnableRetryOnFailure(2, TimeSpan.FromMilliseconds(500), null));
}
