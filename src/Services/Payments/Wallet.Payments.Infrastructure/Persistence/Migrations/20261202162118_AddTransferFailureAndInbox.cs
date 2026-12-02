using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wallet.Payments.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTransferFailureAndInbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FAILURE_DESCRIPTION",
                schema: "PAYMENTS",
                table: "TRANSFERS",
                type: "NVARCHAR2(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FAILURE_REASON",
                schema: "PAYMENTS",
                table: "TRANSFERS",
                type: "VARCHAR2(100)",
                unicode: false,
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "INBOX_MESSAGES",
                schema: "PAYMENTS",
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "INBOX_MESSAGES",
                schema: "PAYMENTS");

            migrationBuilder.DropColumn(
                name: "FAILURE_DESCRIPTION",
                schema: "PAYMENTS",
                table: "TRANSFERS");

            migrationBuilder.DropColumn(
                name: "FAILURE_REASON",
                schema: "PAYMENTS",
                table: "TRANSFERS");
        }
    }
}
