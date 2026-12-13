using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartPocket.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RecurringStartDate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsIncome",
                table: "RecurringTransactions");

            migrationBuilder.RenameColumn(
                name: "FirstDueDate",
                table: "RecurringTransactions",
                newName: "StartDate");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "StartDate",
                table: "RecurringTransactions",
                newName: "FirstDueDate");

            migrationBuilder.AddColumn<bool>(
                name: "IsIncome",
                table: "RecurringTransactions",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            // El tipo se recupera desde la categoría, de donde sale desde esta migración
            migrationBuilder.Sql(
                """
                UPDATE RecurringTransactions
                SET IsIncome = (SELECT c.IsIncome FROM Categories c WHERE c.Id = RecurringTransactions.CategoryId)
                """);
        }
    }
}
