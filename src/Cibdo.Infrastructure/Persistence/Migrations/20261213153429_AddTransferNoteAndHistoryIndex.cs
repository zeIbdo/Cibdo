using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cibdo.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTransferNoteAndHistoryIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_entries_account_id_created_at",
                table: "entries");

            migrationBuilder.AddColumn<string>(
                name: "note",
                table: "ledger_transactions",
                type: "character varying(140)",
                maxLength: 140,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_entries_account_id_created_at_id",
                table: "entries",
                columns: new[] { "account_id", "created_at", "id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_entries_account_id_created_at_id",
                table: "entries");

            migrationBuilder.DropColumn(
                name: "note",
                table: "ledger_transactions");

            migrationBuilder.CreateIndex(
                name: "ix_entries_account_id_created_at",
                table: "entries",
                columns: new[] { "account_id", "created_at" });
        }
    }
}
