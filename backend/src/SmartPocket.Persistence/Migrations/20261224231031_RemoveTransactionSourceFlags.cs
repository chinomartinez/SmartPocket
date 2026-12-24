using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartPocket.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveTransactionSourceFlags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsSystemAdjustment",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "IsTransfer",
                table: "Transactions");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsSystemAdjustment",
                table: "Transactions",
                type: "INTEGER",
                nullable: false,
                computedColumnSql: "CASE WHEN TransactionSourceId = 3 THEN 1 ELSE 0 END",
                stored: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsTransfer",
                table: "Transactions",
                type: "INTEGER",
                nullable: false,
                computedColumnSql: "CASE WHEN TransactionSourceId = 2 THEN 1 ELSE 0 END",
                stored: false);
        }
    }
}
