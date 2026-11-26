using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wallet.Ledger.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialLedger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "LEDGER");

            migrationBuilder.CreateTable(
                name: "ACCOUNTS",
                schema: "LEDGER",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TYPE = table.Column<string>(type: "VARCHAR2(20)", unicode: false, maxLength: 20, nullable: false),
                    OWNER_ID = table.Column<string>(type: "VARCHAR2(100)", unicode: false, maxLength: 100, nullable: true),
                    CURRENCY = table.Column<string>(type: "VARCHAR2(3)", unicode: false, maxLength: 3, nullable: false),
                    OPENED_AT = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    VERSION = table.Column<long>(type: "NUMBER(19)", nullable: false),
                    BALANCE = table.Column<decimal>(type: "NUMBER(19,4)", nullable: false),
                    BALANCE_CURRENCY = table.Column<string>(type: "VARCHAR2(3)", unicode: false, maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ACCOUNTS", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "HOLDS",
                schema: "LEDGER",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    REFERENCE = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    STATUS = table.Column<string>(type: "VARCHAR2(20)", unicode: false, maxLength: 20, nullable: false),
                    CREATED_AT = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    CLOSED_AT = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ACCOUNT_ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    AMOUNT = table.Column<decimal>(type: "NUMBER(19,4)", nullable: false),
                    CURRENCY = table.Column<string>(type: "VARCHAR2(3)", unicode: false, maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HOLDS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_HOLDS_ACCOUNTS_ACCOUNT_ID",
                        column: x => x.ACCOUNT_ID,
                        principalSchema: "LEDGER",
                        principalTable: "ACCOUNTS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ACCOUNTS_OWNER_ID",
                schema: "LEDGER",
                table: "ACCOUNTS",
                column: "OWNER_ID");

            migrationBuilder.CreateIndex(
                name: "UX_HOLDS_ACCOUNT_REFERENCE",
                schema: "LEDGER",
                table: "HOLDS",
                columns: new[] { "ACCOUNT_ID", "REFERENCE" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HOLDS",
                schema: "LEDGER");

            migrationBuilder.DropTable(
                name: "ACCOUNTS",
                schema: "LEDGER");
        }
    }
}
