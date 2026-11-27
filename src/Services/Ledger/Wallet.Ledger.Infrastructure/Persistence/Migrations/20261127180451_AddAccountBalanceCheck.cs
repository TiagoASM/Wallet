using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wallet.Ledger.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountBalanceCheck : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_ACCOUNTS_NON_NEGATIVE_BALANCE",
                schema: "LEDGER",
                table: "ACCOUNTS",
                sql: "TYPE = 'Clearing' OR BALANCE >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ACCOUNTS_NON_NEGATIVE_BALANCE",
                schema: "LEDGER",
                table: "ACCOUNTS");
        }
    }
}
