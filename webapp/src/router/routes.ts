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

// Type helper para rutas
export type AppRoute = (typeof ROUTES)[keyof typeof ROUTES];
