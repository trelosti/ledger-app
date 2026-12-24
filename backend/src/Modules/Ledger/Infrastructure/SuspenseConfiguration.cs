using Ledger.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ledger.Infrastructure;

internal sealed class SuspenseConfiguration : IEntityTypeConfiguration<Suspense>
{
    public const string Sequence = "Sequence";

    public void Configure(EntityTypeBuilder<Suspense> builder)
    {
        builder.ToTable("suspenses", table =>
        {
            table.HasCheckConstraint("ck_suspenses_amount", "amount_minor > 0");
            table.HasCheckConstraint("ck_suspenses_status", "status IN ('Suspense', 'Committed', 'Unwound')");
        });

        builder.HasKey(suspense => suspense.Reference);
        builder.Property(suspense => suspense.Reference)
            .HasColumnName("reference")
            .HasMaxLength(TransactionReference.MaxLength)
            .UseCollation("C")
            .HasConversion<TransactionReferenceConverter>();
        builder.Property(suspense => suspense.Amount).HasColumnName("amount_minor");
        builder.Property(suspense => suspense.Status).HasColumnName("status").HasMaxLength(16).HasConversion<string>();
        builder.Property(suspense => suspense.CreatedAt).HasColumnName("created_at");
        builder.Property(suspense => suspense.FinalizedAt).HasColumnName("finalized_at");
        builder.Property<long>(Sequence).HasColumnName("sequence").UseIdentityAlwaysColumn();
        builder.HasIndex(Sequence).IsUnique();
    }
}
