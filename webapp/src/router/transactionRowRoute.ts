import type { TransactionRowDTO } from "@/api/services/transactions/transactionTypes";
import { getOccurrencePaymentPath, getStatementPaymentsPath, getTransferPath } from "./routes";

/**
 * A dónde ir al tocar una fila de transacción: la ruta de la página dueña de su origen, o null
 * para la manual, que abre su diálogo en la misma pantalla o, desde Reportes, en Transacciones.
 */
export function getTransactionRowRoute(row: TransactionRowDTO): string | null {
  switch (row.origin) {
    case "ManualEntry":
      return null;
    case "RecurringTransaction":
      return getOccurrencePaymentPath(
        row.occurrence.recurringTransactionId,
        row.occurrence.dueDate,
      );
    case "Transfer":
      return getTransferPath(row.transfer.id);
    case "CreditCardStatementPayment":
      return getStatementPaymentsPath(
        row.statementPayment.creditCardId,
        row.statementPayment.statementId,
      );
  }
}
