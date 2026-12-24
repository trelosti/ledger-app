using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ledger.Application;

public static class ApplicationServices
{
    public static IServiceCollection AddLedgerApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);

        return services
            .AddScoped<LedgerOperationRunner>()
            .AddScoped<CreateSuspenseHandler>()
            .AddScoped<CommitSuspenseHandler>()
            .AddScoped<UnwindSuspenseHandler>()
            .AddScoped<GetLedgerHandler>()
            .AddScoped<ListSuspensesHandler>();
    }
}
