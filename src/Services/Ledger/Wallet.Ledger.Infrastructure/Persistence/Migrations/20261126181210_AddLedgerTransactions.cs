using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wallet.Ledger.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLedgerTransactions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TRANSACTIONS",
                schema: "LEDGER",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TYPE = table.Column<string>(type: "VARCHAR2(20)", unicode: false, maxLength: 20, nullable: false),
                    REFERENCE = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    OCCURRED_AT = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TRANSACTIONS", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "POSTINGS",
                schema: "LEDGER",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ACCOUNT_ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    DIRECTION = table.Column<string>(type: "VARCHAR2(10)", unicode: false, maxLength: 10, nullable: false),
                    TRANSACTION_ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    AMOUNT = table.Column<decimal>(type: "NUMBER(19,4)", nullable: false),
                    CURRENCY = table.Column<string>(type: "VARCHAR2(3)", unicode: false, maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_POSTINGS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_POSTINGS_ACCOUNTS_ACCOUNT_ID",
                        column: x => x.ACCOUNT_ID,
                        principalSchema: "LEDGER",
                        principalTable: "ACCOUNTS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_POSTINGS_TRANSACTIONS_TRANSACTION_ID",
                        column: x => x.TRANSACTION_ID,
                        principalSchema: "LEDGER",
                        principalTable: "TRANSACTIONS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_POSTINGS_ACCOUNT_ID",
                schema: "LEDGER",
                table: "POSTINGS",
                column: "ACCOUNT_ID");

            migrationBuilder.CreateIndex(
                name: "IX_POSTINGS_TRANSACTION_ID",
                schema: "LEDGER",
                table: "POSTINGS",
                column: "TRANSACTION_ID");

            migrationBuilder.CreateIndex(
                name: "IX_TRANSACTIONS_REFERENCE",
                schema: "LEDGER",
                table: "TRANSACTIONS",
                column: "REFERENCE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "POSTINGS",
                schema: "LEDGER");

            migrationBuilder.DropTable(
                name: "TRANSACTIONS",
                schema: "LEDGER");
        }
    }
}
