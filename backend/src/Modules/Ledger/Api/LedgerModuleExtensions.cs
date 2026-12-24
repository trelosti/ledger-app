using Ledger.Application;
using Ledger.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ledger.Api;

public static class LedgerModuleExtensions
{
    public static IServiceCollection AddLedgerModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Ledger")
            ?? throw new InvalidOperationException("ConnectionStrings:Ledger is not configured.");

        return services
            .AddExceptionHandler<LedgerExceptionHandler>()
            .AddProblemDetails()
            .AddLedgerApplication()
            .AddLedgerInfrastructure(connectionString);
    }

    public static Task InitializeLedgerModuleAsync(this IServiceProvider services) =>
        services.MigrateLedgerDatabaseAsync();
}
