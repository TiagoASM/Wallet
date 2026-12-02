using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wallet.Payments.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTransferFraudDecisionAndVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FRAUD_OUTCOME",
                schema: "PAYMENTS",
                table: "TRANSFERS",
                type: "VARCHAR2(20)",
                unicode: false,
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FRAUD_SCORE",
                schema: "PAYMENTS",
                table: "TRANSFERS",
                type: "NUMBER(10)",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "VERSION",
                schema: "PAYMENTS",
                table: "TRANSFERS",
                type: "NUMBER(19)",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FRAUD_OUTCOME",
                schema: "PAYMENTS",
                table: "TRANSFERS");

            migrationBuilder.DropColumn(
                name: "FRAUD_SCORE",
                schema: "PAYMENTS",
                table: "TRANSFERS");

            migrationBuilder.DropColumn(
                name: "VERSION",
                schema: "PAYMENTS",
                table: "TRANSFERS");
        }
    }
}
