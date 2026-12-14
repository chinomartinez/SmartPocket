using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartPocket.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RecurringOccurrences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "GeneratesFrom",
                table: "RecurringTransactions",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            // Las reglas existentes generan desde el día en que se crearon (H6). CreatedAt está en
            // UTC; se pasa a la fecha de la zona por defecto (Buenos Aires, UTC-3 sin horario de verano).
            migrationBuilder.Sql(
                "UPDATE RecurringTransactions SET GeneratesFrom = date(CreatedAt, '-3 hours');");

            migrationBuilder.CreateTable(
                name: "RecurringTransactionOccurrences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RecurringTransactionId = table.Column<int>(type: "INTEGER", nullable: false),
                    DueDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    AccountId = table.Column<int>(type: "INTEGER", nullable: false),
                    CategoryId = table.Column<int>(type: "INTEGER", nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                    PlannedAmount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false, defaultValueSql: "datetime('now', 'utc')"),
                    LastModifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true, defaultValueSql: "datetime('now', 'utc')")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecurringTransactionOccurrences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecurringTransactionOccurrences_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecurringTransactionOccurrences_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecurringTransactionOccurrences_RecurringTransactions_RecurringTransactionId",
                        column: x => x.RecurringTransactionId,
                        principalTable: "RecurringTransactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RecurringTransactionOccurrences_AccountId",
                table: "RecurringTransactionOccurrences",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_RecurringTransactionOccurrences_CategoryId",
                table: "RecurringTransactionOccurrences",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_RecurringTransactionOccurrences_RecurringTransactionId_DueDate",
                table: "RecurringTransactionOccurrences",
                columns: new[] { "RecurringTransactionId", "DueDate" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RecurringTransactionOccurrences");

            migrationBuilder.DropColumn(
                name: "GeneratesFrom",
                table: "RecurringTransactions");
        }
    }
}
