/**
 * Recurring Transaction Form Modal
 * Modal para crear una regla recurrente con validación dual (client + server)
 */

import { useCallback, useMemo, useState } from "react";
import { useForm, type Path } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { useCreateRecurringTransaction } from "@/api/services/recurring-transactions/useRecurringTransactions";
import { useAccounts } from "@/api/services/accounts/useAccounts";
import { useCategories } from "@/api/services/categories/useCategories";
import {
  recurrencePatternSchema,
  recurringTransactionSchema,
  type RecurringTransactionFormValues,
} from "./recurringTransactionSchema";
import { toRecurrencePatternRequest } from "./recurrencePattern";
import { getCurrencyChangeWarning } from "./currencyChange";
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
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { IconBox } from "@/components/iconBoxes/IconBox";
import { ErrorAlert } from "@/components/ErrorAlert";
import { todayDateOnly } from "@/utils/dateHelpers";
import { getNumericInputChangeValue, getNumericInputValue } from "@/utils/numericInput";

interface RecurringTransactionFormModalProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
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

function getCreateValues(principalAccountId?: number): RecurringTransactionFormValues {
  return {
    isIncome: false,
    description: "",
    accountId: principalAccountId ?? 0,
    categoryId: 0,
    plannedAmount: 0,
    autoConfirm: false,
    frequency: "Monthly",
    interval: 1,
    // No se preselecciona ningún día
    daysOfWeek: [],
    daysOfMonth: [],
    startDate: todayDateOnly(),
    endType: "never",
    endDate: "",
    occurrenceCount: undefined,
  };
}

export function RecurringTransactionFormModal({
  open,
  onOpenChange,
}: RecurringTransactionFormModalProps) {
  const createMutation = useCreateRecurringTransaction();

  const { data: accounts = [], isLoading: accountsLoading } = useAccounts();

  const principalAccountId = accounts.find((account) => account.isPrincipal)?.id;

  // Se calculan una sola vez por cuenta principal: si "hoy" cambiara entre renders (pasada la
  // medianoche), RHF reiniciaría el formulario y se perdería lo cargado
  const createValues = useMemo(() => getCreateValues(principalAccountId), [principalAccountId]);

  const form = useForm<RecurringTransactionFormValues>({
    resolver: zodResolver(recurringTransactionSchema),
    values: createValues,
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

  // El preview solo se pide con un patrón válido
  const patternResult = recurrencePatternSchema.safeParse(form.watch());
  const previewPattern = patternResult.success
    ? toRecurrencePatternRequest(patternResult.data)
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
      createMutation.reset();
      form.reset(getCreateValues(principalAccountId));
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
    createMutation.mutate(
      {
        accountId: data.accountId,
        categoryId: data.categoryId,
        description: data.description,
        plannedAmount: data.plannedAmount,
        autoConfirm: data.autoConfirm,
        ...toRecurrencePatternRequest(data),
      },
      {
        onSuccess: () => handleOpenChange(false),
        onError: handleFormError,
      },
    );
  };

  const isSubmitting = createMutation.isPending;
  const apiError = createMutation.error as ApiError | null;

  return (
    <Dialog open={open} onOpenChange={handleOpenChange}>
      <DialogContent className="modal-form flex max-h-[calc(100dvh-2rem)] flex-col overflow-hidden sm:max-w-md">
        <DialogHeader className="border-b border-border-subtle pb-4">
          <DialogTitle>Nueva transacción recurrente</DialogTitle>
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
                    <FormLabel className="block text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">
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
                    <FormLabel className="text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">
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
                    <FormLabel className="text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">
                      Cuenta
                    </FormLabel>
                    <Select
                      onValueChange={(value) => {
                        setPreviousAccountId(field.value);
                        field.onChange(parseInt(value));
                      }}
                      value={field.value === 0 ? "" : field.value.toString()}
                      disabled={accountsLoading}
                    >
                      <FormControl>
                        <SelectTrigger className="w-full">
                          <SelectValue placeholder="Selecciona una cuenta" />
                        </SelectTrigger>
                      </FormControl>
                      <SelectContent position="popper" align="center">
                        {accounts.map((account) => (
                          <SelectItem key={account.id} value={account.id.toString()}>
                            <div className="flex items-center gap-2">
                              <IconBox
                                icon={account.icon}
                                size="xs"
                                shape="rounded"
                                backgroundOpacity={20}
                              />
                              <span>
                                {account.name} ({account.currency.code})
                              </span>
                            </div>
                          </SelectItem>
                        ))}
                      </SelectContent>
                    </Select>
                    {currencyChangeWarning && (
                      <p role="status" className="text-xs text-amber-500">
                        {currencyChangeWarning}
                      </p>
                    )}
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
                    <FormLabel className="text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">
                      Categoría
                    </FormLabel>
                    <Select
                      onValueChange={(value) => field.onChange(parseInt(value))}
                      value={field.value === 0 ? "" : field.value.toString()}
                      disabled={categoriesLoading}
                    >
                      <FormControl>
                        <SelectTrigger className="w-full">
                          <SelectValue placeholder="Selecciona una categoría" />
                        </SelectTrigger>
                      </FormControl>
                      <SelectContent position="popper" align="center">
                        {categories.map((category) => (
                          <SelectItem key={category.id} value={category.id.toString()}>
                            <div className="flex items-center gap-2">
                              <IconBox
                                icon={category.icon}
                                size="xs"
                                shape="rounded"
                                backgroundOpacity={20}
                              />
                              <span>{category.name}</span>
                            </div>
                          </SelectItem>
                        ))}
                      </SelectContent>
                    </Select>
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
                    <FormLabel className="text-[11px] font-semibold uppercase tracking-wider text-muted-foreground">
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
                {isSubmitting ? "Guardando..." : "Crear regla"}
              </Button>
            </DialogFooter>
          </form>
        </Form>
      </DialogContent>
    </Dialog>
  );
}
