import type { IconDTO } from "@/api/services/shared/sharedTypes";
import type { TransactionRowDTO } from "@/api/services/transactions/transactionTypes";

/**
 * Título e ícono de una fila de transacción
 */
export interface TransactionRowDisplay {
  title: string;
  icon: IconDTO;
  /** Marca de recurrente: la transacción es de una ocurrencia */
  isRecurring: boolean;
}

/** Ícono fijo de las transferencias, con su color semántico (sp-purple-500) */
export const TRANSFER_ICON: IconDTO = { code: "transfer", colorHex: "#8b5cf6" };

/** Ícono fijo de los pagos de resumen (sp-blue-500) */
export const STATEMENT_PAYMENT_ICON: IconDTO = { code: "credit-card", colorHex: "#3b82f6" };

/**
 * Arma el título y el ícono de una fila según su origen. La manual y la de una
 * ocurrencia usan su categoría; la de una transferencia, la otra cuenta y un ícono fijo; y
 * la de un pago de resumen, la tarjeta con el resumen y un ícono fijo.
 */
export function getTransactionRowDisplay(row: TransactionRowDTO): TransactionRowDisplay {
  switch (row.origin) {
    case "ManualEntry":
      return { title: row.category.name, icon: row.category.icon, isRecurring: false };
    case "RecurringTransaction":
      return { title: row.category.name, icon: row.category.icon, isRecurring: true };
    case "Transfer": {
      const { name } = row.transfer.otherAccount;
      return {
        title: row.isIncome ? `Desde ${name}` : `A ${name}`,
        icon: TRANSFER_ICON,
        isRecurring: false,
      };
    }
    case "CreditCardStatementPayment": {
      const { creditCardName, statementDescription } = row.statementPayment;
      return {
        title: `${creditCardName} · ${statementDescription}`,
        icon: STATEMENT_PAYMENT_ICON,
        isRecurring: false,
      };
    }
  }
}
