using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartPocket.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveTransactionIsManualEntry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsManualEntry",
                table: "Transactions");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsManualEntry",
                table: "Transactions",
                type: "INTEGER",
                nullable: false,
                computedColumnSql: "CASE WHEN TransactionSourceId = 1 THEN 1 ELSE 0 END",
                stored: false);
        }
    }
}
