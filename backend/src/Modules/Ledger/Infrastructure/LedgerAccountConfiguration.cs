using Ledger.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ledger.Infrastructure;

internal sealed class LedgerAccountConfiguration : IEntityTypeConfiguration<LedgerAccount>
{
    private const short SingletonId = 1;
    private const long OpeningBalanceMinor = 100_000;

    public void Configure(EntityTypeBuilder<LedgerAccount> builder)
    {
        builder.ToTable("accounts", table =>
        {
            table.HasCheckConstraint("ck_accounts_singleton", "id = 1");
            table.HasCheckConstraint("ck_accounts_balances", "reserved_minor >= 0 AND booked_minor >= reserved_minor");
        });

        builder.Property<short>("Id").HasColumnName("id").ValueGeneratedNever();
        builder.HasKey("Id");
        builder.Property(account => account.Booked).HasColumnName("booked_minor");
        builder.Property(account => account.Reserved).HasColumnName("reserved_minor");
        builder.Ignore(account => account.Available);

        builder.HasData(new
        {
            Id = SingletonId,
            Booked = Money.FromMinor(OpeningBalanceMinor),
            Reserved = Money.Zero
        });
    }
}
