using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Ledger.Infrastructure.Migrations
{
    public partial class InitialLedger : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "ledger");

            migrationBuilder.CreateTable(
                name: "accounts",
                schema: "ledger",
                columns: table => new
                {
                    id = table.Column<short>(type: "smallint", nullable: false),
                    booked_minor = table.Column<long>(type: "bigint", nullable: false),
                    reserved_minor = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_accounts", x => x.id);
                    table.CheckConstraint("ck_accounts_balances", "reserved_minor >= 0 AND booked_minor >= reserved_minor");
                    table.CheckConstraint("ck_accounts_singleton", "id = 1");
                });

            migrationBuilder.CreateTable(
                name: "suspenses",
                schema: "ledger",
                columns: table => new
                {
                    reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "C"),
                    amount_minor = table.Column<long>(type: "bigint", nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    finalized_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    sequence = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_suspenses", x => x.reference);
                    table.CheckConstraint("ck_suspenses_amount", "amount_minor > 0");
                    table.CheckConstraint("ck_suspenses_status", "status IN ('Suspense', 'Committed', 'Unwound')");
                });

            migrationBuilder.InsertData(
                schema: "ledger",
                table: "accounts",
                columns: new[] { "id", "booked_minor", "reserved_minor" },
                values: new object[] { (short)1, 100000L, 0L });

            migrationBuilder.CreateIndex(
                name: "IX_suspenses_sequence",
                schema: "ledger",
                table: "suspenses",
                column: "sequence",
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "accounts",
                schema: "ledger");

            migrationBuilder.DropTable(
                name: "suspenses",
                schema: "ledger");
        }
    }
}
