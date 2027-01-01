using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Cibdo.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVerifiedTier : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_audit_entries_action",
                table: "audit_entries");

            migrationBuilder.AddColumn<string>(
                name: "details",
                table: "audit_entries",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.InsertData(
                table: "tiers",
                columns: new[] { "id", "name" },
                values: new object[] { new Guid("0193e2a0-0000-7000-8000-000000000002"), "Verified" });

            migrationBuilder.InsertData(
                table: "tier_limits",
                columns: new[] { "currency", "tier_id", "daily_max", "max_per_transfer" },
                values: new object[,]
                {
                    { "AZN", new Guid("0193e2a0-0000-7000-8000-000000000002"), 2500000L, 500000L },
                    { "EUR", new Guid("0193e2a0-0000-7000-8000-000000000002"), 2500000L, 500000L },
                    { "USD", new Guid("0193e2a0-0000-7000-8000-000000000002"), 2500000L, 500000L }
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_audit_entries_action",
                table: "audit_entries",
                sql: "action IN ('WalletFrozen', 'WalletUnfrozen', 'TransferReversed', 'TierChanged')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_audit_entries_action",
                table: "audit_entries");

            migrationBuilder.DeleteData(
                table: "tier_limits",
                keyColumns: new[] { "currency", "tier_id" },
                keyValues: new object[] { "AZN", new Guid("0193e2a0-0000-7000-8000-000000000002") });

            migrationBuilder.DeleteData(
                table: "tier_limits",
                keyColumns: new[] { "currency", "tier_id" },
                keyValues: new object[] { "EUR", new Guid("0193e2a0-0000-7000-8000-000000000002") });

            migrationBuilder.DeleteData(
                table: "tier_limits",
                keyColumns: new[] { "currency", "tier_id" },
                keyValues: new object[] { "USD", new Guid("0193e2a0-0000-7000-8000-000000000002") });

            migrationBuilder.DeleteData(
                table: "tiers",
                keyColumn: "id",
                keyValue: new Guid("0193e2a0-0000-7000-8000-000000000002"));

            migrationBuilder.DropColumn(
                name: "details",
                table: "audit_entries");

            migrationBuilder.AddCheckConstraint(
                name: "ck_audit_entries_action",
                table: "audit_entries",
                sql: "action IN ('WalletFrozen', 'WalletUnfrozen', 'TransferReversed')");
        }
    }
}
