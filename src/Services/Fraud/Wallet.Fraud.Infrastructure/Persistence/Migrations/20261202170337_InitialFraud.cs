using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wallet.Fraud.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialFraud : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "FRAUD");

            migrationBuilder.CreateTable(
                name: "FRAUD_DECISIONS",
                schema: "FRAUD",
                columns: table => new
                {
                    TRANSFER_ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    REQUESTED_BY = table.Column<string>(type: "VARCHAR2(100)", unicode: false, maxLength: 100, nullable: false),
                    SOURCE_ACCOUNT_ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    DESTINATION_ACCOUNT_ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    SCORE = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    OUTCOME = table.Column<string>(type: "VARCHAR2(20)", unicode: false, maxLength: 20, nullable: false),
                    DECIDED_AT = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    REASONS = table.Column<string>(type: "VARCHAR2(200)", unicode: false, maxLength: 200, nullable: false),
                    AMOUNT = table.Column<decimal>(type: "NUMBER(19,4)", nullable: false),
                    CURRENCY = table.Column<string>(type: "VARCHAR2(3)", unicode: false, maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FRAUD_DECISIONS", x => x.TRANSFER_ID);
                });

            migrationBuilder.CreateTable(
                name: "INBOX_MESSAGES",
                schema: "FRAUD",
                columns: table => new
                {
                    EVENT_ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CONSUMER = table.Column<string>(type: "VARCHAR2(200)", unicode: false, maxLength: 200, nullable: false),
                    EVENT_TYPE = table.Column<string>(type: "VARCHAR2(200)", unicode: false, maxLength: 200, nullable: false),
                    PROCESSED_AT = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_INBOX_MESSAGES", x => new { x.EVENT_ID, x.CONSUMER });
                });

            migrationBuilder.CreateTable(
                name: "OUTBOX_MESSAGES",
                schema: "FRAUD",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TYPE = table.Column<string>(type: "VARCHAR2(200)", unicode: false, maxLength: 200, nullable: false),
                    TOPIC = table.Column<string>(type: "VARCHAR2(200)", unicode: false, maxLength: 200, nullable: false),
                    MESSAGE_KEY = table.Column<string>(type: "VARCHAR2(100)", unicode: false, maxLength: 100, nullable: false),
                    PAYLOAD = table.Column<string>(type: "CLOB", nullable: false),
                    OCCURRED_AT = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: false),
                    PROCESSED_AT = table.Column<DateTimeOffset>(type: "TIMESTAMP(7) WITH TIME ZONE", nullable: true),
                    ATTEMPTS = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    LAST_ERROR = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OUTBOX_MESSAGES", x => x.ID);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FRAUD_DECISIONS_OUTCOME",
                schema: "FRAUD",
                table: "FRAUD_DECISIONS",
                columns: new[] { "OUTCOME", "DECIDED_AT" });

            migrationBuilder.CreateIndex(
                name: "IX_OUTBOX_MESSAGES_PENDING",
                schema: "FRAUD",
                table: "OUTBOX_MESSAGES",
                columns: new[] { "PROCESSED_AT", "OCCURRED_AT" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FRAUD_DECISIONS",
                schema: "FRAUD");

            migrationBuilder.DropTable(
                name: "INBOX_MESSAGES",
                schema: "FRAUD");

            migrationBuilder.DropTable(
                name: "OUTBOX_MESSAGES",
                schema: "FRAUD");
        }
    }
}
