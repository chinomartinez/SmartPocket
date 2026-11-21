using SmartPocket.Domain.Accounts;
using SmartPocket.Domain.Transactions;
using SmartPocket.SharedKernel.Entities;
using SmartPocket.SharedKernel.Guards;

namespace SmartPocket.Domain.RecurringTransactions
{
    /// <summary>
    /// Regla de una transacción recurrente. En esta versión la recurrencia es mensual
    /// y se repite el mismo día del mes que el primer vencimiento.
    /// </summary>
    public class RecurringTransaction : BaseAuditEntity<int>
    {
        public Account Account { get; private set; } = default!;
        public int AccountId { get; private set; }

        public Category Category { get; private set; } = default!;
        public int CategoryId { get; private set; }

        /// <summary>
        /// true = ingreso, false = gasto.
        /// </summary>
        public bool IsIncome { get; private set; }

        public string Description { get; private set; } = default!;

        /// <summary>
        /// Monto previsto de la ocurrencia. No es un hecho hasta que se confirma.
        /// </summary>
        public decimal PlannedAmount { get; private set; }

        /// <summary>
        /// Día del mes en el que vence la regla. Si no existe en un mes, se ajusta al último día.
        /// </summary>
        public int DayOfMonth { get; private set; }

        public DateOnly FirstDueDate { get; private set; }

        private RecurringTransaction()
        {
            // PARA EF Core
        }

        public RecurringTransaction(
            int accountId,
            int categoryId,
            bool isIncome,
            string description,
            decimal plannedAmount,
            DateOnly firstDueDate)
        {
            accountId.ThrowIsNegativeOrZero(nameof(accountId));
            categoryId.ThrowIsNegativeOrZero(nameof(categoryId));
            plannedAmount.ThrowIsNegativeOrZero(nameof(plannedAmount));

            if (firstDueDate == default)
                throw new ArgumentException("El primer vencimiento debe ser una fecha válida.", nameof(firstDueDate));

            AccountId = accountId;
            CategoryId = categoryId;
            IsIncome = isIncome;
            Description = description.GetIfNotNullOrWhiteSpace(nameof(description));
            PlannedAmount = plannedAmount;
            FirstDueDate = firstDueDate;
            DayOfMonth = firstDueDate.Day;
        }

        /// <summary>
        /// Calcula el próximo vencimiento de la regla a partir del patrón mensual.
        /// </summary>
        public DateOnly GetNextDueDate(DateOnly today)
        {
            return RecurrenceCalendar.NextMonthlyDueDate(FirstDueDate, DayOfMonth, today);
        }
    }
}
