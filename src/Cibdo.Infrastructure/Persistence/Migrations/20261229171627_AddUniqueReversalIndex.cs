using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cibdo.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueReversalIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_ledger_transactions_reverses_transaction_id",
                table: "ledger_transactions");

            migrationBuilder.CreateIndex(
                name: "ix_ledger_transactions_reverses_transaction_id",
                table: "ledger_transactions",
                column: "reverses_transaction_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_ledger_transactions_reverses_transaction_id",
                table: "ledger_transactions");

            migrationBuilder.CreateIndex(
                name: "ix_ledger_transactions_reverses_transaction_id",
                table: "ledger_transactions",
                column: "reverses_transaction_id");
        }
    }
}
