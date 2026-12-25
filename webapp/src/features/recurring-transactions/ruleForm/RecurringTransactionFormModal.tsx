/**
 * Recurring Transaction Form Modal
 * Modal para crear o editar una regla recurrente con validación dual (client + server).
 * Editar no cambia lo ya guardado: solo afecta a las Programadas (P1).
 */

import { useCallback, useMemo, useState } from "react";
import { useForm, type Path } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import {
  useCreateRecurringTransaction,
  useUpdateRecurringTransaction,
} from "@/api/services/recurring-transactions/useRecurringTransactions";
import type {
  RecurrencePreviewRequest,
  RecurringTransactionDetailDTO,
} from "@/api/services/recurring-transactions/recurringTransactionTypes";
import { useAccounts } from "@/api/services/accounts/useAccounts";
import { useCategories } from "@/api/services/categories/useCategories";
import {
  createRecurrencePatternSchema,
  createRecurringTransactionSchema,
  type RecurringTransactionFormValues,
} from "./recurringTransactionSchema";
import { getCreateValues, getEditValues } from "./ruleFormValues";
import { toRecurrencePatternRequest } from "./recurrencePattern";
import { getCurrencyChangeWarning } from "../shared/currencyChange";
import { RecurrencePatternFields } from "./RecurrencePatternFields";
import { RecurrencePreview } from "./RecurrencePreview";
import { useFormErrorHandler } from "@/hooks/useFormErrorHandler";
import type { ApiError } from "@/api/types";
import {
  Dialog,
  DialogContent,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import {
  Form,
  FormControl,
  FormField,
  FormItem,
  FormLabel,
  FormMessage,
} from "@/components/ui/form";
import { Input } from "@/components/ui/input";
import { Checkbox } from "@/components/ui/checkbox";
import { Button } from "@/components/ui/button";
import { ErrorAlert } from "@/components/ErrorAlert";
import { getNumericInputChangeValue, getNumericInputValue } from "@/utils/numericInput";
import { cn } from "@/utils/utils";
import { AccountSelect } from "../shared/AccountSelect";
import { CategorySelect } from "../shared/CategorySelect";
import { CurrencyChangeWarning } from "../shared/CurrencyChangeWarning";
import { LABEL_CLASS } from "../shared/formStyles";
import { REACTIVATE_ON_SAVE_WARNING } from "../rules/ruleStatus";

interface RecurringTransactionFormModalProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  /** La regla que se edita; sin ella, se crea una nueva */
  rule?: RecurringTransactionDetailDTO;
}

/** Campos del patrón que pueden recibir un error del cálculo del preview */
const PATTERN_FIELDS: Path<RecurringTransactionFormValues>[] = [
  "frequency",
  "interval",
  "daysOfWeek",
  "daysOfMonth",
  "startDate",
  "endDate",
  "occurrenceCount",
];

const PREVIEW_ERROR_TYPE = "preview";

export function RecurringTransactionFormModal({
  open,
  onOpenChange,
  rule,
}: RecurringTransactionFormModalProps) {
  const isEditing = rule !== undefined;
  const createMutation = useCreateRecurringTransaction();
  const updateMutation = useUpdateRecurringTransaction();
  const activeMutation = isEditing ? updateMutation : createMutation;

  const { data: accounts = [], isLoading: accountsLoading } = useAccounts();

  const principalAccountId = accounts.find((account) => account.isPrincipal)?.id;

  // Se calculan una sola vez por cuenta principal (o por regla): si "hoy" cambiara entre renders
  // (pasada la medianoche), RHF reiniciaría el formulario y se perdería lo cargado
  const initialValues = useMemo(
    () => (rule ? getEditValues(rule) : getCreateValues(principalAccountId)),
    [rule, principalAccountId],
  );

  // Al editar, "Comienza el" y "Termina el" pueden quedar como estaban aunque sean pasados (C8)
  const originalStartDate = rule?.startDate;
  const originalEndDate = rule?.endDate ?? null;
  const original = useMemo(
    () =>
      originalStartDate === undefined
        ? undefined
        : { startDate: originalStartDate, endDate: originalEndDate },
    [originalStartDate, originalEndDate],
  );
  const formSchema = useMemo(() => createRecurringTransactionSchema(original), [original]);
  const patternSchema = useMemo(() => createRecurrencePatternSchema(original), [original]);

  const form = useForm<RecurringTransactionFormValues>({
    resolver: zodResolver(formSchema),
    values: initialValues,
  });

  const isIncome = form.watch("isIncome");
  const accountId = form.watch("accountId");
  const plannedAmount = form.watch("plannedAmount");

  // Cuenta elegida antes de la actual, para avisar el cambio de moneda (H3)
  const [previousAccountId, setPreviousAccountId] = useState<number>();

  const currencyChangeWarning = getCurrencyChangeWarning(
    plannedAmount,
    accounts.find((account) => account.id === previousAccountId)?.currency,
    accounts.find((account) => account.id === accountId)?.currency,
  );

  // El preview solo se pide con un patrón válido. Al editar lleva la regla: lo guardado cuenta
  const patternResult = patternSchema.safeParse(form.watch());
  const previewPattern: RecurrencePreviewRequest | null = patternResult.success
    ? { ...toRecurrencePatternRequest(patternResult.data), recurringTransactionId: rule?.id }
    : null;

  // Los errores del cálculo (por ejemplo, "entre esas fechas no hay vencimientos") se muestran
  // debajo de su campo, no en el preview (H34)
  const handlePreviewErrorChange = useCallback(
    (error: ApiError | null) => {
      PATTERN_FIELDS.forEach((name) => {
        if (form.getFieldState(name).error?.type === PREVIEW_ERROR_TYPE) {
          form.clearErrors(name);
        }
      });

      error?.errors?.forEach(({ propertyName, message }) => {
        const name = PATTERN_FIELDS.find(
          (field) => field.toLowerCase() === propertyName?.toLowerCase(),
        );
        if (name) form.setError(name, { type: PREVIEW_ERROR_TYPE, message });
      });
    },
    [form],
  );

  const { data: categories = [], isLoading: categoriesLoading } = useCategories(isIncome);

  const handleFormError = useFormErrorHandler(form);

  const handleOpenChange = (isOpen: boolean) => {
    if (!isOpen) {
      activeMutation.reset();
      form.reset();
      setPreviousAccountId(undefined);
    }
    onOpenChange(isOpen);
  };

  // El tipo solo filtra las categorías; si cambia, se borra la categoría elegida (H32)
  const handleTypeChange = (value: boolean) => {
    if (value === form.getValues("isIncome")) return;
    form.setValue("isIncome", value);
    form.setValue("categoryId", 0);
  };

  const onSubmit = (data: RecurringTransactionFormValues) => {
    const command = {
      accountId: data.accountId,
      categoryId: data.categoryId,
      description: data.description,
      plannedAmount: data.plannedAmount,
      autoConfirm: data.autoConfirm,
      ...toRecurrencePatternRequest(data),
    };
    const callbacks = {
      onSuccess: () => handleOpenChange(false),
      onError: handleFormError,
    };

    if (rule) {
      updateMutation.mutate({ id: rule.id, data: command }, callbacks);
      return;
    }
    createMutation.mutate(command, callbacks);
  };

  const isSubmitting = activeMutation.isPending;
  const apiError = activeMutation.error as ApiError | null;

  return (
    <Dialog open={open} onOpenChange={handleOpenChange}>
      <DialogContent className="modal-form flex max-h-[calc(100dvh-2rem)] flex-col overflow-hidden sm:max-w-md">
        <DialogHeader className="border-b border-border-subtle pb-4">
          <DialogTitle>
            {isEditing ? "Editar transacción recurrente" : "Nueva transacción recurrente"}
          </DialogTitle>
        </DialogHeader>

        <Form {...form}>
          <form onSubmit={form.handleSubmit(onSubmit)} className="flex min-h-0 flex-1 flex-col">
            {/* Scroll sin barra visible, como el carrusel de tarjetas */}
            <div className="min-h-0 flex-1 space-y-4 overflow-y-auto pb-4 [scrollbar-width:none] [&::-webkit-scrollbar]:hidden">
              {apiError && <ErrorAlert error={apiError} />}

              {/* Tipo */}
              <FormField
                control={form.control}
                name="isIncome"
                render={({ field }) => (
                  <FormItem>
                    <FormLabel className={cn(LABEL_CLASS, "block")}>
                      Tipo
                    </FormLabel>
                    <FormControl>
                      <div className="flex gap-3">
                        <Button
                          type="button"
                          variant={field.value === false ? "destructive" : "outline"}
                          onClick={() => handleTypeChange(false)}
                          className="flex-1"
                        >
                          💸 Gasto
                        </Button>
                        <Button
                          type="button"
                          variant={field.value === true ? "success" : "outline"}
                          onClick={() => handleTypeChange(true)}
                          className="flex-1"
                        >
                          💰 Ingreso
                        </Button>
                      </div>
                    </FormControl>
                    <FormMessage />
                  </FormItem>
                )}
              />

              {/* Descripción */}
              <FormField
                control={form.control}
                name="description"
                render={({ field }) => (
                  <FormItem>
                    <FormLabel className={LABEL_CLASS}>
                      Descripción
                    </FormLabel>
                    <FormControl>
                      <Input placeholder="Ej: Alquiler, sueldo, internet..." {...field} />
                    </FormControl>
                    <FormMessage />
                  </FormItem>
                )}
              />

              {/* Cuenta */}
              <FormField
                control={form.control}
                name="accountId"
                render={({ field }) => (
                  <FormItem>
                    <FormLabel className={LABEL_CLASS}>
                      Cuenta
                    </FormLabel>
                    <AccountSelect
                      accounts={accounts}
                      value={field.value}
                      onChange={(value) => {
                        setPreviousAccountId(field.value);
                        field.onChange(value);
                      }}
                      disabled={accountsLoading}
                    />
                    <CurrencyChangeWarning warning={currencyChangeWarning} />
                    <FormMessage />
                  </FormItem>
                )}
              />

              {/* Categoría */}
              <FormField
                control={form.control}
                name="categoryId"
                render={({ field }) => (
                  <FormItem>
                    <FormLabel className={LABEL_CLASS}>
                      Categoría
                    </FormLabel>
                    <CategorySelect
                      categories={categories}
                      value={field.value}
                      onChange={field.onChange}
                      disabled={categoriesLoading}
                    />
                    <FormMessage />
                  </FormItem>
                )}
              />

              {/* Monto */}
              <FormField
                control={form.control}
                name="plannedAmount"
                render={({ field }) => (
                  <FormItem>
                    <FormLabel className={LABEL_CLASS}>
                      Monto planificado
                    </FormLabel>
                    <FormControl>
                      <Input
                        type="number"
                        step="0.01"
                        min="0"
                        placeholder="0.00"
                        {...field}
                        value={getNumericInputValue(field.value, true)}
                        onChange={(event) => field.onChange(getNumericInputChangeValue(event))}
                      />
                    </FormControl>
                    <FormMessage />
                  </FormItem>
                )}
              />

              <RecurrencePatternFields form={form} />

              <RecurrencePreview
                pattern={previewPattern}
                onErrorChange={handlePreviewErrorChange}
              />

              {/* Confirmación automática */}
              <FormField
                control={form.control}
                name="autoConfirm"
                render={({ field }) => (
                  <FormItem className="flex flex-row items-start gap-3 space-y-0 rounded-md border border-border p-4">
                    <FormControl>
                      <Checkbox checked={field.value} onCheckedChange={(checked) => field.onChange(checked === true)} />
                    </FormControl>
                    <div className="space-y-1 leading-none">
                      <FormLabel>Confirmación automática</FormLabel>
                      <p className="text-sm text-text-quaternary">
                        Se confirma sola el día del vencimiento. Si ese día no se pudo, queda
                        pendiente para que la confirmes vos
                      </p>
                    </div>
                  </FormItem>
                )}
              />
            </div>

            {rule?.status === "Cancelled" && (
              <p role="status" className="shrink-0 text-sm text-amber-500">
                {REACTIVATE_ON_SAVE_WARNING}
              </p>
            )}

            <DialogFooter className="shrink-0 flex-col gap-3 border-t border-border-subtle pt-4 sm:flex-row sm:justify-end">
              <Button
                type="button"
                variant="outline"
                onClick={() => handleOpenChange(false)}
                disabled={isSubmitting}
                className="w-full sm:w-auto"
              >
                Cancelar
              </Button>
              <Button type="submit" disabled={isSubmitting} className="w-full sm:w-auto">
                {isSubmitting ? "Guardando..." : isEditing ? "Guardar cambios" : "Crear regla"}
              </Button>
            </DialogFooter>
          </form>
        </Form>
      </DialogContent>
    </Dialog>
  );
}
