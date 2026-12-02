using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wallet.Fraud.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountOwners : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ACCOUNT_OWNERS",
                schema: "FRAUD",
                columns: table => new
                {
                    ACCOUNT_ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    OWNER_ID = table.Column<string>(type: "VARCHAR2(100)", unicode: false, maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ACCOUNT_OWNERS", x => x.ACCOUNT_ID);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ACCOUNT_OWNERS",
                schema: "FRAUD");
        }
    }
}
