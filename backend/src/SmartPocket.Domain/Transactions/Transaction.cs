using SmartPocket.Domain.Accounts;
using SmartPocket.SharedKernel.Entities;
using SmartPocket.SharedKernel.Guards;

namespace SmartPocket.Domain.Transactions
{
    public class Transaction : BaseAuditEntity<int>
    {
        public Account Account { get; private set; } = default!;
        public int AccountId { get; private set; }

        public Category Category { get; private set; } = default!;
        public int? CategoryId { get; private set; }

        public decimal Amount { get; private set; }

        //public Money AccountMoney { get; private set; } = default!;

        /// <summary>
        /// Obtiene el monto con signo, dependiendo de si es un ingreso o un gasto.
        /// Campo calculado que devuelve el monto positivo para ingresos y negativo para gastos.
        /// </summary>
        public decimal SignedAmount
        {
            get => IsIncome ? Amount : -Amount;
            private set { }
        }

        public DateOnly EffectiveDate { get; private set; }
        public string? Description { get; private set; }
        public bool IsIncome { get; private set; }

        public TransactionSource TransactionSource { get; private set; } = default!;
        public TransactionSourceType TransactionSourceId { get; private set; }

        /// <summary>
        /// Campo calculado para facilitar las consultas
        /// </summary>
        public bool IsSystemAdjustment 
        { 
            get  => TransactionSourceId == TransactionSourceType.SystemAdjustment; 
            private set { }
        }

        /// <summary>
        /// Campo calculado para facilitar las consultas
        /// </summary>
        public bool IsTransfer 
        { 
            get  => TransactionSourceId == TransactionSourceType.Transfer; 
            private set { }
        }

        /// <summary>
        /// Campo calculado para facilitar las consultas
        /// </summary>
        public bool IsManualEntry 
        { 
            get  => TransactionSourceId == TransactionSourceType.ManualEntry; 
            private set { }
        }

        private Transaction()
        {
            // PARA EF Core
        }

        public void Update(
            int accountId,
            decimal amount,
            DateOnly effectiveDate,
            bool isIncome,
            string? description,
            int? categoryId)
        {
            if (TransactionSourceId == TransactionSourceType.None)
            {
                throw new InvalidOperationException("El origen de la transacción debe establecerse antes de actualizarla.");
            }

            if (TransactionSourceId == TransactionSourceType.SystemAdjustment)
            {
                throw new InvalidOperationException("Los ajustes del sistema no se pueden actualizar.");
            }

            if (MustHaveCategory(TransactionSourceId) && !categoryId.HasValue)
            {
                throw new InvalidOperationException("Las transacciones ingresadas manualmente o recurrentes deben tener una categoría.");
            }

            // Por el momento
            if (!MustHaveCategory(TransactionSourceId) && categoryId.HasValue)
            {
                throw new InvalidOperationException("Solo las transacciones ingresadas manualmente o recurrentes pueden tener una categoría.");
            }

            accountId.ThrowIsNegativeOrZero(nameof(accountId));
            amount.ThrowIsNegativeOrZero(nameof(amount));
            ValditeEffectiveDate(effectiveDate);

            AccountId = accountId;
            Amount = amount;
            EffectiveDate = effectiveDate;
            IsIncome = isIncome;
            Description = description;
            CategoryId = categoryId;
        }

        /// <summary>
        /// Convierte el pago de una regla recurrente que se elimina en una transacción manual: se edita
        /// y se elimina desde Transacciones (H27). Los datos y el saldo no cambian.
        /// </summary>
        public void ConvertToManualEntry()
        {
            if (TransactionSourceId != TransactionSourceType.RecurringTransaction)
                throw new InvalidOperationException("Solo el pago de una regla recurrente pasa a ser una transacción manual.");

            TransactionSourceId = TransactionSourceType.ManualEntry;
        }

        public static Transaction CreateAsSystemAdjustment(
            int accountId,
            decimal amount,
            string description)
        {
            accountId.ThrowIsNegativeOrZero(nameof(accountId));

            if (amount == 0)
            {
                throw new ArgumentException("El monto no puede ser cero para los ajustes del sistema.", nameof(amount));
            }

            if (string.IsNullOrWhiteSpace(description))
            {
                throw new ArgumentException("La descripción no puede ser nula ni estar vacía para los ajustes del sistema.", nameof(description));
            }

            var absoluteAmount = Math.Abs(amount);

            var adjustment = new Transaction
            {
                AccountId = accountId,
                Amount = absoluteAmount,
                EffectiveDate = DateOnly.FromDateTime(DateTime.UtcNow),
                IsIncome = amount >= 0,
                Description = description,
                TransactionSourceId = TransactionSourceType.SystemAdjustment
            };

            return adjustment;
        }

        public static Transaction CreateAsTransfer(
            int accountId,
            decimal amount,
            DateOnly effectiveDate,
            bool isIncome,
            string? description)
        {
            accountId.ThrowIsNegativeOrZero(nameof(accountId));
            amount.ThrowIsNegativeOrZero(nameof(amount));

            ValditeEffectiveDate(effectiveDate);

            var transferTransaction = new Transaction
            {
                AccountId = accountId,
                Amount = amount,
                EffectiveDate = effectiveDate,
                IsIncome = isIncome,
                Description = description,
                TransactionSourceId = TransactionSourceType.Transfer
            };

            return transferTransaction;
        }

        public static Transaction CreateAsManualEntry(
            int accountId,
            int categoryId,
            decimal amount,
            DateOnly effectiveDate,
            bool isIncome,
            string? description)
        {
            accountId.ThrowIsNegativeOrZero(nameof(accountId));
            categoryId.ThrowIsNegativeOrZero(nameof(categoryId));
            amount.ThrowIsNegativeOrZero(nameof(amount));

            ValditeEffectiveDate(effectiveDate);

            var manualEntryTransaction = new Transaction
            {
                AccountId = accountId,
                Amount = amount,
                EffectiveDate = effectiveDate,
                IsIncome = isIncome,
                Description = description,
                CategoryId = categoryId,
                TransactionSourceId = TransactionSourceType.ManualEntry
            };

            return manualEntryTransaction;
        }

        /// <summary>
        /// Crea la transacción de una ocurrencia confirmada de una regla recurrente. Lleva categoría;
        /// el tipo (ingreso o gasto) sale de ella.
        /// </summary>
        public static Transaction CreateAsRecurringTransaction(
            int accountId,
            int categoryId,
            decimal amount,
            DateOnly effectiveDate,
            bool isIncome,
            string description)
        {
            accountId.ThrowIsNegativeOrZero(nameof(accountId));
            categoryId.ThrowIsNegativeOrZero(nameof(categoryId));
            amount.ThrowIsNegativeOrZero(nameof(amount));

            ValditeEffectiveDate(effectiveDate);

            return new Transaction
            {
                AccountId = accountId,
                Amount = amount,
                EffectiveDate = effectiveDate,
                IsIncome = isIncome,
                Description = description.GetIfNotNullOrWhiteSpace(nameof(description)),
                CategoryId = categoryId,
                TransactionSourceId = TransactionSourceType.RecurringTransaction
            };
        }

        public static Transaction CreateAsCreditCardStatementPayment(
            int accountId,
            decimal amount,
            DateOnly effectiveDate)
        {
            accountId.ThrowIsNegativeOrZero(nameof(accountId));
            amount.ThrowIsNegativeOrZero(nameof(amount));

            ValditeEffectiveDate(effectiveDate);

            var paymentTransaction = new Transaction
            {
                AccountId = accountId,
                Amount = amount,
                EffectiveDate = effectiveDate,
                Description = null,
                IsIncome = false,
                CategoryId = null,
                TransactionSourceId = TransactionSourceType.CreditCardStatementPayment
            };

            return paymentTransaction;
        }

        /// <summary>
        /// Las transacciones manuales y las de una regla recurrente deben tener categoría.
        /// </summary>
        private static bool MustHaveCategory(TransactionSourceType source)
        {
            return source is TransactionSourceType.ManualEntry or TransactionSourceType.RecurringTransaction;
        }

        private static void ValditeEffectiveDate(DateOnly effectiveDate)
        {
            if (effectiveDate == default)
            {
                throw new ArgumentException("La fecha efectiva debe ser válida.", nameof(effectiveDate));
            }

            if (effectiveDate > DateOnly.FromDateTime(DateTime.UtcNow))
            {
                throw new ArgumentException("La fecha efectiva no puede ser futura.", nameof(effectiveDate));
            }
        }
    }
}
