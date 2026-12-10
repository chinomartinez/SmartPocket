using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartPocket.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RecurrencePattern : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Frequency",
                table: "RecurringTransactions",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "Monthly");

            migrationBuilder.AddColumn<int>(
                name: "Interval",
                table: "RecurringTransactions",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "DaysOfWeek",
                table: "RecurringTransactions",
                type: "TEXT",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "DaysOfMonth",
                table: "RecurringTransactions",
                type: "TEXT",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<DateOnly>(
                name: "EndDate",
                table: "RecurringTransactions",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OccurrenceCount",
                table: "RecurringTransactions",
                type: "INTEGER",
                nullable: true);

            // Las reglas existentes son mensuales de un solo día.
            migrationBuilder.Sql(
                "UPDATE RecurringTransactions SET DaysOfMonth = '[' || DayOfMonth || ']';");

            migrationBuilder.DropColumn(
                name: "DayOfMonth",
                table: "RecurringTransactions");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DayOfMonth",
                table: "RecurringTransactions",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            // El modelo anterior solo soporta un día del mes: se toma el del primer vencimiento.
            migrationBuilder.Sql(
                "UPDATE RecurringTransactions SET DayOfMonth = CAST(strftime('%d', FirstDueDate) AS INTEGER);");

            migrationBuilder.DropColumn(
                name: "DaysOfMonth",
                table: "RecurringTransactions");

            migrationBuilder.DropColumn(
                name: "DaysOfWeek",
                table: "RecurringTransactions");

            migrationBuilder.DropColumn(
                name: "EndDate",
                table: "RecurringTransactions");

            migrationBuilder.DropColumn(
                name: "Frequency",
                table: "RecurringTransactions");

            migrationBuilder.DropColumn(
                name: "Interval",
                table: "RecurringTransactions");

            migrationBuilder.DropColumn(
                name: "OccurrenceCount",
                table: "RecurringTransactions");
        }
    }
}
