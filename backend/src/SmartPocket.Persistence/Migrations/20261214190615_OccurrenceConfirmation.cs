using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartPocket.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OccurrenceConfirmation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ConfirmedBy",
                table: "RecurringTransactionOccurrences",
                type: "TEXT",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TransactionId",
                table: "RecurringTransactionOccurrences",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.InsertData(
                table: "TransactionSources",
                columns: new[] { "Id", "Name" },
                values: new object[] { 5, "RecurringTransaction" });

            migrationBuilder.CreateIndex(
                name: "IX_RecurringTransactionOccurrences_TransactionId",
                table: "RecurringTransactionOccurrences",
                column: "TransactionId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_RecurringTransactionOccurrences_Transactions_TransactionId",
                table: "RecurringTransactionOccurrences",
                column: "TransactionId",
                principalTable: "Transactions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RecurringTransactionOccurrences_Transactions_TransactionId",
                table: "RecurringTransactionOccurrences");

            migrationBuilder.DropIndex(
                name: "IX_RecurringTransactionOccurrences_TransactionId",
                table: "RecurringTransactionOccurrences");

            migrationBuilder.DeleteData(
                table: "TransactionSources",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DropColumn(
                name: "ConfirmedBy",
                table: "RecurringTransactionOccurrences");

            migrationBuilder.DropColumn(
                name: "TransactionId",
                table: "RecurringTransactionOccurrences");
        }
    }
}
