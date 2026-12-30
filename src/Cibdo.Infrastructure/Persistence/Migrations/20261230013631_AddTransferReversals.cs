using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Cibdo.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTransferReversals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_audit_entries_action",
                table: "audit_entries");

            migrationBuilder.AddColumn<Guid>(
                name: "ledger_transaction_id",
                table: "audit_entries",
                type: "uuid",
                nullable: true);

            migrationBuilder.InsertData(
                table: "accounts",
                columns: new[] { "id", "balance", "code", "created_at", "currency", "normal_balance", "updated_at", "wallet_id" },
                values: new object[,]
                {
                    { new Guid("0193e2a0-0000-7000-8000-000000000201"), 0L, "fraud-loss-AZN", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "AZN", "Debit", null, null },
                    { new Guid("0193e2a0-0000-7000-8000-000000000202"), 0L, "fraud-loss-USD", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "USD", "Debit", null, null },
                    { new Guid("0193e2a0-0000-7000-8000-000000000203"), 0L, "fraud-loss-EUR", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "EUR", "Debit", null, null }
                });

            migrationBuilder.CreateIndex(
                name: "ix_audit_entries_ledger_transaction_id",
                table: "audit_entries",
                column: "ledger_transaction_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_audit_entries_action",
                table: "audit_entries",
                sql: "action IN ('WalletFrozen', 'WalletUnfrozen', 'TransferReversed')");

            migrationBuilder.AddForeignKey(
                name: "fk_audit_entries_ledger_transactions_ledger_transaction_id",
                table: "audit_entries",
                column: "ledger_transaction_id",
                principalTable: "ledger_transactions",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_audit_entries_ledger_transactions_ledger_transaction_id",
                table: "audit_entries");

            migrationBuilder.DropIndex(
                name: "ix_audit_entries_ledger_transaction_id",
                table: "audit_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_audit_entries_action",
                table: "audit_entries");

            migrationBuilder.DeleteData(
                table: "accounts",
                keyColumn: "id",
                keyValue: new Guid("0193e2a0-0000-7000-8000-000000000201"));

            migrationBuilder.DeleteData(
                table: "accounts",
                keyColumn: "id",
                keyValue: new Guid("0193e2a0-0000-7000-8000-000000000202"));

            migrationBuilder.DeleteData(
                table: "accounts",
                keyColumn: "id",
                keyValue: new Guid("0193e2a0-0000-7000-8000-000000000203"));

            migrationBuilder.DropColumn(
                name: "ledger_transaction_id",
                table: "audit_entries");

            migrationBuilder.AddCheckConstraint(
                name: "ck_audit_entries_action",
                table: "audit_entries",
                sql: "action IN ('WalletFrozen', 'WalletUnfrozen')");
        }
    }
}
