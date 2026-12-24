using Npgsql;

namespace Ledger.Infrastructure;

public static class DatabaseAvailability
{
    public static bool IsUnavailable(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is TimeoutException or NpgsqlException and not PostgresException
                || current is PostgresException { IsTransient: true })
            {
                return true;
            }
        }

        return false;
    }
}
