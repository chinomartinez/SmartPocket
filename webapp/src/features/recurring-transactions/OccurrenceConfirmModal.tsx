/**
 * Diálogo para confirmar una ocurrencia (Pendiente, Vencida, Omitida o, por adelantado, Programada),
 * precargado con la copia de la plantilla (H22, H31). Crea la transacción del pago real.
 */

import { useMemo } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { useAccounts } from "@/api/services/accounts/useAccounts";
import { useCategories } from "@/api/services/categories/useCategories";
import { useConfirmOccurrence } from "@/api/services/recurring-transactions/useRecurringTransactions";
import type { UpcomingOccurrenceDTO } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import type { ApiError } from "@/api/types";
import { useFormErrorHandler } from "@/hooks/useFormErrorHandler";
import { ErrorAlert } from "@/components/ErrorAlert";
import { IconBox } from "@/components/iconBoxes/IconBox";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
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
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { formatDateOnlyLabel, todayDateOnly } from "@/utils/dateHelpers";
import { getNumericInputChangeValue, getNumericInputValue } from "@/utils/numericInput";
import { getCurrencyChangeWarning } from "./currencyChange";
import { getConfirmButtonLabel } from "./occurrenceStatus";
import { occurrenceConfirmSchema, type OccurrenceConfirmFormValues } from "./occurrenceConfirmSchema";

interface OccurrenceConfirmModalProps {
  /** La ocurrencia a confirmar; null cierra el diálogo */
  occurrence: UpcomingOccurrenceDTO | null;
  onClose: () => void;
}

const LABEL_CLASS = "text-[11px] font-semibold uppercase tracking-wider text-muted-foreground";

function getInitialValues(occurrence: UpcomingOccurrenceDTO | null): OccurrenceConfirmFormValues {
  return {
    amount: occurrence?.amount ?? 0,
    // La fecha de pago viene con hoy (H22)
    paymentDate: todayDateOnly(),
    accountId: occurrence?.account.id ?? 0,
    categoryId: occurrence?.category.id ?? 0,
    description: occurrence?.description ?? "",
  };
}

export function OccurrenceConfirmModal({ occurrence, onClose }: OccurrenceConfirmModalProps) {
  const confirmMutation = useConfirmOccurrence();

  const { data: accounts = [], isLoading: accountsLoading } = useAccounts();

  // Solo categorías del mismo tipo que la planificada (H26)
  const isIncome = occurrence?.isIncome ?? false;
  const { data: categories = [], isLoading: categoriesLoading } = useCategories(isIncome);

  // Se calculan una vez por ocurrencia: si "hoy" cambiara entre renders, RHF reiniciaría el
  // formulario y se perdería lo cargado
  const initialValues = useMemo(() => getInitialValues(occurrence), [occurrence]);

  const form = useForm<OccurrenceConfirmFormValues>({
    resolver: zodResolver(occurrenceConfirmSchema),
    values: initialValues,
  });

  const amount = form.watch("amount");
  const accountId = form.watch("accountId");

  // Aviso si la cuenta elegida tiene otra moneda que la planificada (H3)
  const currencyChangeWarning = getCurrencyChangeWarning(
    amount,
    occurrence?.currency,
    accounts.find((account) => account.id === accountId)?.currency,
  );

  const handleFormError = useFormErrorHandler(form);

  const handleClose = () => {
    confirmMutation.reset();
    form.reset(getInitialValues(null));
    onClose();
  };

  const onSubmit = (data: OccurrenceConfirmFormValues) => {
    if (!occurrence) return;

    confirmMutation.mutate(
      {
        recurringTransactionId: occurrence.recurringTransactionId,
        dueDate: occurrence.dueDate,
        data,
      },
      {
        onSuccess: handleClose,
        onError: handleFormError,
      },
    );
  };

  const isSubmitting = confirmMutation.isPending;
  const apiError = confirmMutation.error as ApiError | null;

  return (
    <Dialog open={occurrence !== null} onOpenChange={(isOpen) => !isOpen && handleClose()}>
      <DialogContent className="modal-form flex max-h-[calc(100dvh-2rem)] flex-col overflow-hidden sm:max-w-md">
        <DialogHeader className="border-b border-border-subtle pb-4">
          <DialogTitle>{occurrence?.description}</DialogTitle>
          <DialogDescription>
            {occurrence && `Vencimiento del ${formatDateOnlyLabel(occurrence.dueDate)}`}
          </DialogDescription>
        </DialogHeader>

        <Form {...form}>
          <form onSubmit={form.handleSubmit(onSubmit)} className="flex min-h-0 flex-1 flex-col">
            <div className="min-h-0 flex-1 space-y-4 overflow-y-auto pb-4 [scrollbar-width:none] [&::-webkit-scrollbar]:hidden">
              {apiError && <ErrorAlert error={apiError} />}

              {/* Monto */}
              <FormField
                control={form.control}
                name="amount"
                render={({ field }) => (
                  <FormItem>
                    <FormLabel className={LABEL_CLASS}>Monto</FormLabel>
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

              {/* Fecha de pago */}
              <FormField
                control={form.control}
                name="paymentDate"
                render={({ field }) => (
                  <FormItem>
                    <FormLabel className={LABEL_CLASS}>Fecha de pago</FormLabel>
                    <FormControl>
                      <Input type="date" max={todayDateOnly()} {...field} />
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
                    <FormLabel className={LABEL_CLASS}>Cuenta</FormLabel>
                    <Select
                      onValueChange={(value) => field.onChange(parseInt(value))}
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
                    <FormLabel className={LABEL_CLASS}>Categoría</FormLabel>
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

              {/* Descripción */}
              <FormField
                control={form.control}
                name="description"
                render={({ field }) => (
                  <FormItem>
                    <FormLabel className={LABEL_CLASS}>Descripción</FormLabel>
                    <FormControl>
                      <Input {...field} />
                    </FormControl>
                    <FormMessage />
                  </FormItem>
                )}
              />
            </div>

            <DialogFooter className="shrink-0 flex-col gap-3 border-t border-border-subtle pt-4 sm:flex-row sm:justify-end">
              <Button
                type="button"
                variant="outline"
                onClick={handleClose}
                disabled={isSubmitting}
                className="w-full sm:w-auto"
              >
                Cancelar
              </Button>
              <Button type="submit" disabled={isSubmitting} className="w-full sm:w-auto">
                {isSubmitting ? "Guardando..." : getConfirmButtonLabel(isIncome)}
              </Button>
            </DialogFooter>
          </form>
        </Form>
      </DialogContent>
    </Dialog>
  );
}
