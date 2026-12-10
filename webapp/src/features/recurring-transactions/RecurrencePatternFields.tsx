/**
 * Recurrence Pattern Fields
 * Campos del patrón de recurrencia: frecuencia, intervalo, días, primer vencimiento y fin
 */

import type { UseFormReturn } from "react-hook-form";
import { Calendar, X } from "lucide-react";
import type {
  RecurrenceFrequency,
  WeekDay,
} from "@/api/services/recurring-transactions/recurringTransactionTypes";
import {
  FormControl,
  FormField,
  FormItem,
  FormLabel,
  FormMessage,
} from "@/components/ui/form";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { isValidDateOnly } from "@/utils/dateHelpers";
import { getNumericInputChangeValue, getNumericInputValue } from "@/utils/numericInput";
import {
  RECURRENCE_FREQUENCIES,
  type RecurringTransactionFormValues,
} from "./recurringTransactionSchema";
import {
  FREQUENCY_LABELS,
  WEEK_DAYS,
  getDayOfMonth,
  getIntervalUnit,
  getWeekDay,
} from "./recurrencePattern";

const LABEL_CLASS = "text-[11px] font-semibold uppercase tracking-wider text-muted-foreground";
const MONTH_DAYS = Array.from({ length: 31 }, (_, index) => index + 1);

const END_TYPE_OPTIONS: { value: RecurringTransactionFormValues["endType"]; label: string }[] = [
  { value: "never", label: "Nunca" },
  { value: "date", label: "En fecha" },
  { value: "count", label: "Cantidad" },
];

interface RecurrencePatternFieldsProps {
  form: UseFormReturn<RecurringTransactionFormValues>;
}

function toggle<T>(values: T[], value: T): T[] {
  return values.includes(value) ? values.filter((item) => item !== value) : [...values, value];
}

export function RecurrencePatternFields({ form }: RecurrencePatternFieldsProps) {
  const frequency = form.watch("frequency");
  const interval = form.watch("interval");
  const daysOfMonth = form.watch("daysOfMonth");
  const endType = form.watch("endType");

  const isOnce = frequency === "Once";
  const hasAdjustedDays = frequency === "Monthly" && daysOfMonth.some((day) => day > 28);

  // Preselecciona el día del primer vencimiento si no hay días elegidos
  const handleFrequencyChange = (value: RecurrenceFrequency) => {
    form.setValue("frequency", value, { shouldValidate: form.formState.isSubmitted });

    const firstDueDate = form.getValues("firstDueDate");
    if (!isValidDateOnly(firstDueDate)) return;

    if (value === "Weekly" && form.getValues("daysOfWeek").length === 0) {
      form.setValue("daysOfWeek", [getWeekDay(firstDueDate)]);
    }
    if (value === "Monthly" && form.getValues("daysOfMonth").length === 0) {
      form.setValue("daysOfMonth", [getDayOfMonth(firstDueDate)]);
    }
    if (value === "Once") {
      form.setValue("endType", "never");
    }
  };

  // Con un solo día elegido (o ninguno), los días siguen al primer vencimiento
  const handleFirstDueDateChange = (value: string) => {
    form.setValue("firstDueDate", value, { shouldValidate: form.formState.isSubmitted });
    if (!isValidDateOnly(value)) return;

    if (form.getValues("daysOfWeek").length <= 1) {
      form.setValue("daysOfWeek", [getWeekDay(value)]);
    }
    if (form.getValues("daysOfMonth").length <= 1) {
      form.setValue("daysOfMonth", [getDayOfMonth(value)]);
    }
  };

  return (
    <>
      {/* Frecuencia e intervalo */}
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
        <FormField
          control={form.control}
          name="frequency"
          render={({ field }) => (
            <FormItem>
              <FormLabel className={LABEL_CLASS}>Frecuencia</FormLabel>
              <Select
                onValueChange={(value) => handleFrequencyChange(value as RecurrenceFrequency)}
                value={field.value}
              >
                <FormControl>
                  <SelectTrigger className="w-full">
                    <SelectValue />
                  </SelectTrigger>
                </FormControl>
                <SelectContent position="popper" align="center">
                  {RECURRENCE_FREQUENCIES.map((option) => (
                    <SelectItem key={option} value={option}>
                      {FREQUENCY_LABELS[option]}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
              <FormMessage />
            </FormItem>
          )}
        />

        {!isOnce && (
          <FormField
            control={form.control}
            name="interval"
            render={({ field }) => (
              <FormItem>
                <FormLabel className={LABEL_CLASS}>Repetir cada</FormLabel>
                <div className="flex items-center gap-2">
                  <FormControl>
                    <Input
                      type="number"
                      step="1"
                      min="1"
                      className="w-20"
                      {...field}
                      value={getNumericInputValue(field.value)}
                      onChange={(event) => field.onChange(getNumericInputChangeValue(event))}
                    />
                  </FormControl>
                  <span className="text-sm text-muted-foreground">
                    {getIntervalUnit(frequency, interval ?? 1)}
                  </span>
                </div>
                <FormMessage />
              </FormItem>
            )}
          />
        )}
      </div>

      {/* Días de la semana */}
      {frequency === "Weekly" && (
        <FormField
          control={form.control}
          name="daysOfWeek"
          render={({ field }) => (
            <FormItem>
              <FormLabel className={LABEL_CLASS}>Días de la semana</FormLabel>
              <div className="grid grid-cols-7 gap-1">
                {WEEK_DAYS.map((day) => {
                  const isSelected = field.value.includes(day.value);
                  return (
                    <Button
                      key={day.value}
                      type="button"
                      size="sm"
                      variant={isSelected ? "default" : "outline"}
                      aria-pressed={isSelected}
                      aria-label={day.label}
                      className="px-0 capitalize"
                      onClick={() => field.onChange(toggle<WeekDay>(field.value, day.value))}
                    >
                      {day.short}
                    </Button>
                  );
                })}
              </div>
              <FormMessage />
            </FormItem>
          )}
        />
      )}

      {/* Días del mes */}
      {frequency === "Monthly" && (
        <FormField
          control={form.control}
          name="daysOfMonth"
          render={({ field }) => (
            <FormItem>
              <FormLabel className={LABEL_CLASS}>Días del mes</FormLabel>
              <div className="flex flex-wrap items-center gap-2">
                {[...field.value]
                  .sort((a, b) => a - b)
                  .map((day) => (
                    <span
                      key={day}
                      className="inline-flex h-8 items-center gap-1 rounded-md bg-primary pl-3 pr-1 text-sm font-medium text-primary-foreground"
                    >
                      {day}
                      <button
                        type="button"
                        aria-label={`Quitar día ${day}`}
                        onClick={() => field.onChange(field.value.filter((item) => item !== day))}
                        className="rounded p-1 transition-colors hover:bg-primary-foreground/20"
                      >
                        <X className="h-3 w-3" />
                      </button>
                    </span>
                  ))}

                {field.value.length < MONTH_DAYS.length && (
                  // Se resetea a vacío para que el select funcione como acción "agregar"
                  <Select
                    value=""
                    onValueChange={(value) => field.onChange([...field.value, Number(value)])}
                  >
                    <SelectTrigger size="sm" className="w-auto" aria-label="Agregar día del mes">
                      <SelectValue placeholder="+ Agregar día" />
                    </SelectTrigger>
                    <SelectContent position="popper" className="max-h-60">
                      {MONTH_DAYS.filter((day) => !field.value.includes(day)).map((day) => (
                        <SelectItem key={day} value={String(day)}>
                          Día {day}
                        </SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                )}
              </div>
              {hasAdjustedDays && (
                <p className="text-xs text-text-quaternary">
                  Si un día no existe en el mes, se usa el último día. Los días que coinciden se
                  cuentan una sola vez.
                </p>
              )}
              <FormMessage />
            </FormItem>
          )}
        />
      )}

      {/* Primer vencimiento */}
      <FormField
        control={form.control}
        name="firstDueDate"
        render={({ field }) => (
          <FormItem>
            <FormLabel className={LABEL_CLASS}>
              {isOnce ? "Vencimiento" : "Primer vencimiento"}
            </FormLabel>
            <FormControl>
              <div className="relative">
                <Input
                  type="date"
                  {...field}
                  onChange={(event) => handleFirstDueDateChange(event.target.value)}
                  className="pr-10"
                />
                <Calendar className="pointer-events-none absolute right-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
              </div>
            </FormControl>
            <FormMessage />
          </FormItem>
        )}
      />

      {/* Fin */}
      {!isOnce && (
        <FormField
          control={form.control}
          name="endType"
          render={({ field }) => (
            <FormItem>
              <FormLabel className={LABEL_CLASS}>Termina</FormLabel>
              <div className="grid grid-cols-3 gap-2">
                {END_TYPE_OPTIONS.map((option) => (
                  <Button
                    key={option.value}
                    type="button"
                    size="sm"
                    variant={field.value === option.value ? "default" : "outline"}
                    aria-pressed={field.value === option.value}
                    onClick={() => field.onChange(option.value)}
                  >
                    {option.label}
                  </Button>
                ))}
              </div>
              <FormMessage />
            </FormItem>
          )}
        />
      )}

      {!isOnce && endType === "date" && (
        <FormField
          control={form.control}
          name="endDate"
          render={({ field }) => (
            <FormItem>
              <FormLabel className={LABEL_CLASS}>Fecha de fin</FormLabel>
              <FormControl>
                <Input type="date" {...field} />
              </FormControl>
              <FormMessage />
            </FormItem>
          )}
        />
      )}

      {!isOnce && endType === "count" && (
        <FormField
          control={form.control}
          name="occurrenceCount"
          render={({ field }) => (
            <FormItem>
              <FormLabel className={LABEL_CLASS}>Cantidad de ocurrencias</FormLabel>
              <FormControl>
                <Input
                  type="number"
                  step="1"
                  min="1"
                  placeholder="Ej: 12"
                  {...field}
                  value={getNumericInputValue(field.value)}
                  onChange={(event) => field.onChange(getNumericInputChangeValue(event))}
                />
              </FormControl>
              <FormMessage />
            </FormItem>
          )}
        />
      )}
    </>
  );
}
