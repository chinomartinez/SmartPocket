/**
 * Routes Configuration
 *
 * Define todas las rutas de la aplicación como constantes.
 * Usar estas constantes en lugar de strings hardcodeados.
 */

export const ROUTES = {
  HOME: "/",
  DASHBOARD: "/dashboard",
  ACCOUNTS: "/accounts",
  CREDIT_CARDS: "/credit-cards",
  TRANSACTIONS: "/transactions",
  TRANSFERS: "/transfers",
  RECURRING: "/recurring",
  RECURRING_DETAIL: "/recurring/:id",
  CATEGORIES: "/categories",
  REPORTS: "/reports",
  SETTINGS: "/settings",
  TEST_ERRORS: "/test-errors", // TEMPORAL - Eliminar después de pruebas
} as const;

/**
 * Ruta del detalle de una regla recurrente.
 */
export function getRecurringDetailPath(id: number): string {
  return ROUTES.RECURRING_DETAIL.replace(":id", String(id));
}

/**
 * Parámetro del detalle de una regla con el vencimiento de la ocurrencia cuyo pago se edita.
 */
export const DUE_DATE_PARAM = "vencimiento";

/**
 * Ruta del detalle de una regla con el diálogo de editar el pago de una ocurrencia abierto.
 */
export function getOccurrencePaymentPath(ruleId: number, dueDate: string): string {
  return `${getRecurringDetailPath(ruleId)}?${DUE_DATE_PARAM}=${dueDate}`;
}

/**
 * Parámetro de Transacciones con el id de la transacción manual que se abre.
 */
export const TRANSACTION_PARAM = "transaccion";

/**
 * Ruta de Transacciones con el diálogo de una transacción manual abierto.
 */
export function getManualTransactionPath(id: number): string {
  return `${ROUTES.TRANSACTIONS}?${TRANSACTION_PARAM}=${id}`;
}

/**
 * Parámetro de Transferencias con el id de la transferencia que se abre.
 */
export const TRANSFER_PARAM = "transferencia";

/**
 * Ruta de Transferencias con el diálogo de una transferencia abierto.
 */
export function getTransferPath(id: number): string {
  return `${ROUTES.TRANSFERS}?${TRANSFER_PARAM}=${id}`;
}

/**
 * Parámetros de Tarjetas con la tarjeta que se elige y el resumen cuyos pagos se abren.
 */
export const CREDIT_CARD_PARAM = "tarjeta";
export const STATEMENT_PARAM = "resumen";

/**
 * Ruta de Tarjetas con el diálogo de los pagos de un resumen abierto.
 */
export function getStatementPaymentsPath(creditCardId: number, statementId: number): string {
  return `${ROUTES.CREDIT_CARDS}?${CREDIT_CARD_PARAM}=${creditCardId}&${STATEMENT_PARAM}=${statementId}`;
}

// Type helper para rutas
export type AppRoute = (typeof ROUTES)[keyof typeof ROUTES];
