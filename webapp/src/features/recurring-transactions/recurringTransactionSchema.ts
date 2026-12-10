/**
 * Recurring Transaction Schema
 * Schema de validación con Zod para el formulario de reglas recurrentes
 */

import { z } from "zod";
import { dateOnlySchema } from "@/utils/dateSchema";
import { isValidDateOnly } from "@/utils/dateHelpers";
import { includesFirstDueDate } from "./recurrencePattern";

export const MAX_INTERVAL = 99;
export const MAX_OCCURRENCE_COUNT = 1000;

export const RECURRENCE_FREQUENCIES = ["Once", "Daily", "Weekly", "Monthly", "Yearly"] as const;
export const RECURRENCE_END_TYPES = ["never", "date", "count"] as const;

const recurrencePatternShape = {
  frequency: z.enum(RECURRENCE_FREQUENCIES, "Seleccioná una frecuencia válida"),

  // Se valida en el refine: no aplica a la frecuencia única
  interval: z.number("El intervalo debe ser un número válido").optional(),

  daysOfWeek: z.array(z.literal([0, 1, 2, 3, 4, 5, 6], "El día de la semana no es válido")),

  daysOfMonth: z.array(
    z
      .number()
      .int("El día del mes debe ser un número entero")
      .min(1, "El día del mes debe estar entre 1 y 31")
      .max(31, "El día del mes debe estar entre 1 y 31"),
  ),

  firstDueDate: dateOnlySchema,

  endType: z.enum(RECURRENCE_END_TYPES),

  // Se validan en el refine según el tipo de fin
  endDate: z.string(),
  occurrenceCount: z.number("La cantidad debe ser un número válido").optional(),
};

type RecurrencePatternShapeValues = z.infer<z.ZodObject<typeof recurrencePatternShape>>;

function refineRecurrencePattern(values: RecurrencePatternShapeValues, ctx: z.RefinementCtx) {
  const isOnce = values.frequency === "Once";

  if (
    !isOnce &&
    (values.interval === undefined ||
      !Number.isInteger(values.interval) ||
      values.interval < 1 ||
      values.interval > MAX_INTERVAL)
  ) {
    ctx.addIssue({
      code: "custom",
      path: ["interval"],
      message: `El intervalo debe ser un número entero entre 1 y ${MAX_INTERVAL}`,
    });
  }

  if (values.frequency === "Weekly" && values.daysOfWeek.length === 0) {
    ctx.addIssue({
      code: "custom",
      path: ["daysOfWeek"],
      message: "Elegí al menos un día de la semana",
    });
  }

  if (values.frequency === "Monthly" && values.daysOfMonth.length === 0) {
    ctx.addIssue({
      code: "custom",
      path: ["daysOfMonth"],
      message: "Elegí al menos un día del mes",
    });
  }

  if (!includesFirstDueDate(values)) {
    ctx.addIssue({
      code: "custom",
      path: ["firstDueDate"],
      message: "El primer vencimiento debe caer en uno de los días elegidos",
    });
  }

  if (isOnce) {
    if (values.endType !== "never") {
      ctx.addIssue({
        code: "custom",
        path: ["endType"],
        message: "El fin no aplica a la frecuencia única",
      });
    }
    return;
  }

  if (values.endType === "date") {
    if (!isValidDateOnly(values.endDate)) {
      ctx.addIssue({
        code: "custom",
        path: ["endDate"],
        message: "La fecha de fin debe ser válida (YYYY-MM-DD)",
      });
    } else if (values.endDate < values.firstDueDate) {
      ctx.addIssue({
        code: "custom",
        path: ["endDate"],
        message: "El fin no puede ser anterior al primer vencimiento",
      });
    }
  }

  if (
    values.endType === "count" &&
    (values.occurrenceCount === undefined ||
      !Number.isInteger(values.occurrenceCount) ||
      values.occurrenceCount < 1 ||
      values.occurrenceCount > MAX_OCCURRENCE_COUNT)
  ) {
    ctx.addIssue({
      code: "custom",
      path: ["occurrenceCount"],
      message: `La cantidad debe ser un número entero entre 1 y ${MAX_OCCURRENCE_COUNT}`,
    });
  }
}

/**
 * Solo el patrón: se usa para decidir si se pide el preview.
 */
export const recurrencePatternSchema = z
  .object(recurrencePatternShape)
  .superRefine(refineRecurrencePattern);

export const recurringTransactionSchema = z
  .object({
    isIncome: z.boolean(),

    description: z
      .string()
      .trim()
      .min(1, "La descripción es requerida")
      .max(300, "La descripción no puede superar 300 caracteres"),

    accountId: z
      .number("Debe seleccionar una cuenta válida")
      .int("Debe ser un número entero")
      .positive("Debe seleccionar una cuenta válida"),

    categoryId: z
      .number("Debe seleccionar una categoría válida")
      .int("Debe ser un número entero")
      .positive("Debe seleccionar una categoría válida"),

    plannedAmount: z
      .number("El monto debe ser un número válido")
      .positive("El monto debe ser mayor a 0"),

    ...recurrencePatternShape,
  })
  .superRefine(refineRecurrencePattern);

export type RecurrencePatternFormValues = z.infer<typeof recurrencePatternSchema>;
export type RecurringTransactionFormValues = z.infer<typeof recurringTransactionSchema>;
