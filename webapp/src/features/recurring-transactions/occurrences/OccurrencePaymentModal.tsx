/**
 * Diálogo del pago de una ocurrencia (H31), en dos modos:
 * - confirmar una Pendiente, Vencida, Omitida o, por adelantado, Programada: precargado con la copia
 *   de la plantilla (H22), crea la transacción del pago real;
 * - editar la transacción de una Confirmada: precargado con la transacción, la corrige (H25).
 */

import { useMemo } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { useAccounts } from "@/api/services/accounts/useAccounts";
import { useCategories } from "@/api/services/categories/useCategories";
import {
  useConfirmOccurrence,
  useUpdateOccurrenceTransaction,
} from "@/api/services/recurring-transactions/useRecurringTransactions";
import type { OccurrenceItemDTO } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import type { ApiError } from "@/api/types";
import { useFormErrorHandler } from "@/hooks/useFormErrorHandler";
import { ErrorAlert } from "@/components/ErrorAlert";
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
import { formatDateOnlyLabel, todayDateOnly } from "@/utils/dateHelpers";
import { getNumericInputChangeValue, getNumericInputValue } from "@/utils/numericInput";
import { AccountSelect } from "../shared/AccountSelect";
import { CategorySelect } from "../shared/CategorySelect";
import { getCurrencyChangeWarning } from "../shared/currencyChange";
import { CurrencyChangeWarning } from "../shared/CurrencyChangeWarning";
import { LABEL_CLASS } from "../shared/formStyles";
import {
  getOccurrencePaymentValues,
  getPaymentSubmitLabel,
  type OccurrencePaymentMode,
} from "./occurrencePayment";
import { occurrencePaymentSchema, type OccurrencePaymentFormValues } from "./occurrencePaymentSchema";

interface OccurrencePaymentModalProps {
  /** La ocurrencia a confirmar o editar; null cierra el diálogo */
  occurrence: OccurrenceItemDTO | null;
  mode: OccurrencePaymentMode;
  onClose: () => void;
}

export function OccurrencePaymentModal({ occurrence, mode, onClose }: OccurrencePaymentModalProps) {
  const confirmMutation = useConfirmOccurrence();
  const updateMutation = useUpdateOccurrenceTransaction();
  const activeMutation = mode === "edit" ? updateMutation : confirmMutation;

  const { data: accounts = [], isLoading: accountsLoading } = useAccounts();

  // Solo categorías del mismo tipo que la planificada (H26)
  const isIncome = occurrence?.isIncome ?? false;
  const { data: categories = [], isLoading: categoriesLoading } = useCategories(isIncome);

  // Se calculan una vez por ocurrencia: si "hoy" cambiara entre renders, RHF reiniciaría el
  // formulario y se perdería lo cargado
  const initialValues = useMemo(
    () => getOccurrencePaymentValues(occurrence, mode, todayDateOnly()),
    [occurrence, mode],
  );

  const form = useForm<OccurrencePaymentFormValues>({
    resolver: zodResolver(occurrencePaymentSchema),
    values: initialValues,
  });

  const amount = form.watch("amount");
  const accountId = form.watch("accountId");

  // Aviso si la cuenta elegida tiene otra moneda que la de la ocurrencia (H3): al confirmar, la de
  // la copia; al editar, la de la cuenta del pago
  const currencyChangeWarning = getCurrencyChangeWarning(
    amount,
    occurrence?.currency,
    accounts.find((account) => account.id === accountId)?.currency,
  );

  const handleFormError = useFormErrorHandler(form);

  const handleClose = () => {
    activeMutation.reset();
    form.reset(getOccurrencePaymentValues(null, mode, todayDateOnly()));
    onClose();
  };

  const onSubmit = (data: OccurrencePaymentFormValues) => {
    if (!occurrence) return;

    activeMutation.mutate(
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

  const isSubmitting = activeMutation.isPending;
  const apiError = activeMutation.error as ApiError | null;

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
                    <AccountSelect
                      accounts={accounts}
                      value={field.value}
                      onChange={field.onChange}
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
                    <FormLabel className={LABEL_CLASS}>Categoría</FormLabel>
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
                {isSubmitting ? "Guardando..." : getPaymentSubmitLabel(mode, isIncome)}
              </Button>
            </DialogFooter>
          </form>
        </Form>
      </DialogContent>
    </Dialog>
  );
}
