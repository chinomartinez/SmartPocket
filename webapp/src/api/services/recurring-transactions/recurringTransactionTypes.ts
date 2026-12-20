/**
 * Recurring Transaction Types
 * Tipos de datos para la gestión de transacciones recurrentes
 */

import type { CurrencyItemDTO } from "../currencies/currencyItemDTO";
import type { IconDTO } from "../shared/sharedTypes";

// ============================================================================
// Patrón de recurrencia
// ============================================================================

export type RecurrenceFrequency = "Once" | "Daily" | "Weekly" | "Monthly" | "Yearly";

/**
 * Día de la semana: 0 = domingo ... 6 = sábado (igual que Date.getDay y DayOfWeek de .NET).
 */
export type WeekDay = 0 | 1 | 2 | 3 | 4 | 5 | 6;

export interface RecurrencePatternRequest {
  frequency: RecurrenceFrequency;
  interval: number;
  daysOfWeek: WeekDay[];
  daysOfMonth: number[];
  /** "Comienza el" ("Fecha" en la única) */
  startDate: string; // YYYY-MM-DD (DateOnly)
  endDate: string | null; // YYYY-MM-DD (DateOnly)
  occurrenceCount: number | null;
}

// ============================================================================
// DTOs para Querys
// ============================================================================

export interface RecurringTransactionAccountDTO {
  id: number;
  name: string;
  icon: IconDTO;
}

export interface RecurringTransactionCategoryDTO {
  id: number;
  name: string;
  icon: IconDTO;
}

/**
 * Estado de una regla. Solo se guarda la cancelación: Activa y Finalizada se calculan con la línea
 * de tiempo (C7).
 */
export type RecurringTransactionStatus = "Active" | "Finished" | "Cancelled";

export interface RecurringTransactionGetDTO {
  id: number;
  description: string;
  /** Sale de la categoría */
  isIncome: boolean;
  plannedAmount: number;
  frequency: RecurrenceFrequency;
  interval: number;
  daysOfWeek: WeekDay[];
  daysOfMonth: number[];
  startDate: string; // YYYY-MM-DD (DateOnly)
  endDate: string | null; // YYYY-MM-DD (DateOnly)
  occurrenceCount: number | null;
  /** Cancelada si tiene fecha de cancelación; si no, Activa si le queda alguna Programada o Pendiente, o Finalizada */
  status: RecurringTransactionStatus;
  /** Fecha de cancelación; null si no está cancelada */
  cancelledOn: string | null; // YYYY-MM-DD (DateOnly)
  /** Lo de hoy sin resolver o la Programada más cercana desde hoy (nunca una Vencida); null si no le queda ninguna */
  nextOccurrenceDate: string | null; // YYYY-MM-DD (DateOnly)
  /** Cantidad de Vencidas */
  overdueCount: number;
  currency: CurrencyItemDTO;
  account: RecurringTransactionAccountDTO;
  category: RecurringTransactionCategoryDTO;
}

// ============================================================================
// Próximos
// ============================================================================

/**
 * Estado de una ocurrencia. "Vencida" no es un estado: es una Pendiente con fecha pasada.
 */
export type OccurrenceStatus = "Scheduled" | "Pending" | "Confirmed" | "Skipped";

/**
 * Quién confirmó una ocurrencia: el usuario o la confirmación automática.
 */
export type OccurrenceConfirmedBy = "Manual" | "Automatic";

export interface UpcomingOccurrencesRequest {
  /** Último día del período (incluido); siempre empieza hoy */
  to: string; // YYYY-MM-DD (DateOnly)
  /** null: ingresos y gastos */
  isIncome: boolean | null;
  accountId: number | null;
  categoryId: number | null;
  search: string;
}

/**
 * Ocurrencia de Próximos y del detalle de la regla. Se identifica por regla + vencimiento.
 */
export interface OccurrenceItemDTO {
  recurringTransactionId: number;
  dueDate: string; // YYYY-MM-DD (DateOnly)
  status: OccurrenceStatus;
  /** Solo en una Confirmada */
  confirmedBy: OccurrenceConfirmedBy | null;
  /** Marca "No se pudo confirmar automáticamente": solo en una Pendiente o Vencida */
  autoConfirmFailed: boolean;
  /** Fecha de pago de la transacción: solo en una Confirmada */
  paymentDate: string | null; // YYYY-MM-DD (DateOnly)
  description: string;
  /** Sale de la categoría */
  isIncome: boolean;
  /** Real si está Confirmada; si no, el planificado */
  amount: number;
  currency: CurrencyItemDTO;
  account: RecurringTransactionAccountDTO;
  category: RecurringTransactionCategoryDTO;
  /** Confirmada u Omitida por adelantado que la regla ya no genera: al deshacerla, desaparece (C10) */
  disappearsOnUndo: boolean;
}

// ============================================================================
// Detalle de la regla
// ============================================================================

export interface RecurringTransactionDetailDTO extends RecurringTransactionGetDTO {
  /** Sello "Autoconfirmación" */
  autoConfirm: boolean;
  /** Pendientes con fecha anterior a hoy, de la más antigua a la más nueva */
  overdue: OccurrenceItemDTO[];
  /** Las primeras 5 desde hoy, más lo resuelto por adelantado que quede más lejos */
  nextOccurrences: OccurrenceItemDTO[];
  /** Cantidad de Confirmadas: la advertencia de eliminar la regla */
  registeredPaymentCount: number;
}

/**
 * Período del historial (desde y hasta incluidos), con el mismo filtro que Transacciones.
 */
export interface RecurringTransactionHistoryRequest {
  from: string; // YYYY-MM-DD (DateOnly)
  to: string; // YYYY-MM-DD (DateOnly)
}

// ============================================================================
// DTOs para Commands
// ============================================================================

export interface RecurringTransactionCreateCommand extends RecurrencePatternRequest {
  accountId: number;
  categoryId: number;
  description: string;
  plannedAmount: number;
  /** Se confirma sola el día del vencimiento */
  autoConfirm: boolean;
}

/**
 * Editar la regla: los mismos datos que al crearla. Lo ya guardado no cambia.
 */
export type RecurringTransactionUpdateCommand = RecurringTransactionCreateCommand;

/**
 * Datos del pago real al confirmar una ocurrencia o al editar su transacción. La ocurrencia va en
 * la URL (regla + vencimiento).
 */
export interface OccurrencePaymentCommand {
  amount: number;
  /** No puede ser posterior a hoy */
  paymentDate: string; // YYYY-MM-DD (DateOnly)
  accountId: number;
  /** Del mismo tipo que la categoría planificada */
  categoryId: number;
  description: string;
}

export interface RecurringTransactionCreateResponse {
  id: number;
}

/**
 * El patrón para el preview. Al editar lleva la regla: sus ocurrencias guardadas ocupan su fecha y
 * cuentan para el fin.
 */
export interface RecurrencePreviewRequest extends RecurrencePatternRequest {
  recurringTransactionId?: number;
}

export interface RecurrencePreviewResponse {
  /** Las próximas Programadas desde hoy; la primera es el primer vencimiento */
  dueDates: string[]; // YYYY-MM-DD (DateOnly)
  /** Dónde termina la regla: su última fecha, guardada o Programada. Null sin fin */
  lastDueDate?: string | null; // YYYY-MM-DD (DateOnly)
  /** Cuántas Programadas quedan desde hoy. Null sin fin */
  remainingCount?: number | null;
}
