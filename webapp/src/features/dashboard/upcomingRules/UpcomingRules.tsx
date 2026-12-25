/**
 * Widget de próximos del dashboard: hasta 5 reglas Activas de la cuenta, cada una con lo de hoy sin
 * resolver o lo próximo Programado, y la etiqueta con la cantidad de Vencidas, ordenadas por fecha. "Confirmar" abre el
 * mismo diálogo de ocurrencia que Recurrentes. Una regla que solo tiene Vencidas va al final, sin
 * ocurrencia ni "Confirmar": se resuelve desde su detalle.
 */

import { useState } from "react";
import { ArrowRightIcon } from "@heroicons/react/24/outline";
import { Link } from "react-router-dom";
import { useDashboardUpcomingRules } from "@/api/services/dashboard/useDashboard";
import type { OccurrenceItemDTO } from "@/api/services/recurring-transactions/recurringTransactionTypes";
import { IconBox } from "@/components/iconBoxes/IconBox";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { OccurrencePaymentModal } from "@/features/recurring-transactions/occurrences/OccurrencePaymentModal";
import { getRecurringDetailPath, ROUTES } from "@/router/routes";
import { formatDaysUntil, todayDateOnly } from "@/utils/dateHelpers";
import { formatSignedCurrency } from "@/utils/formatters";
import {
  formatOverdueCount,
  getOccurrenceBadge,
  OVERDUE_COUNT_BADGE_CLASS_NAME,
} from "@/utils/occurrenceBadges";
import { cn } from "@/utils/utils";
import { getUpcomingRuleRow } from "./upcomingRuleRow";

interface UpcomingRulesProps {
  accountId: number;
}

export function UpcomingRules({ accountId }: UpcomingRulesProps) {
  const today = todayDateOnly();
  const { data: rules, isLoading, error } = useDashboardUpcomingRules(accountId);

  // Ocurrencia que se está confirmando; null con el diálogo cerrado
  const [confirming, setConfirming] = useState<OccurrenceItemDTO | null>(null);

  return (
    <>
      <Card className="group glass-card glass-card-hover gap-0 p-6 hover:scale-105 hover:shadow-2xl transition-all duration-300 shadow-xl">
        <CardHeader className="p-0 mb-4">
          <div className="flex items-center justify-between">
            <CardTitle className="text-base font-semibold text-text-secondary">
              Próximos
            </CardTitle>
            <Link
              to={ROUTES.RECURRING}
              className="flex items-center gap-1.5 text-sm text-sp-blue-400 hover:text-sp-blue-300 transition-colors"
            >
              <span>Ver todo</span>
              <ArrowRightIcon className="h-4 w-4" />
            </Link>
          </div>
        </CardHeader>

        <CardContent className="p-0">
          {isLoading && (
            <div className="space-y-3">
              {[...Array(4)].map((_, idx) => (
                <div key={idx} className="flex items-center gap-3 p-3">
                  <Skeleton className="h-10 w-10 rounded-lg" />
                  <div className="flex-1 space-y-2">
                    <Skeleton className="h-4 w-32" />
                    <Skeleton className="h-3 w-24" />
                  </div>
                  <Skeleton className="h-4 w-20" />
                </div>
              ))}
            </div>
          )}

          {error && (
            <div className="py-8 text-center">
              <p className="text-sm text-red-400">Error al cargar los próximos</p>
            </div>
          )}

          {!isLoading && !error && rules?.length === 0 && (
            <div className="py-12 text-center">
              <p className="mb-2 text-sm text-text-quaternary">Nada por pagar ni cobrar</p>
              <p className="text-xs text-text-tertiary">
                Las transacciones recurrentes de esta cuenta aparecen acá
              </p>
            </div>
          )}

          {!isLoading && !error && rules && rules.length > 0 && (
            <ul className="space-y-3">
              {rules.map((rule) => {
                const next = rule.nextOccurrence;
                const row = getUpcomingRuleRow(rule);
                const status = next ? getOccurrenceBadge(next.status, next.dueDate, today) : null;

                return (
                  <li
                    key={rule.recurringTransactionId}
                    className="flex items-center gap-3 rounded-xl border border-slate-500/10 bg-slate-500/[0.05] p-3"
                  >
                    <IconBox
                      icon={row.icon}
                      size="sm"
                      shape="rounded"
                      backgroundOpacity={20}
                    />

                    <div className="min-w-0 flex-1">
                      <Link
                        to={getRecurringDetailPath(rule.recurringTransactionId)}
                        className="block truncate text-sm font-medium text-foreground hover:underline"
                      >
                        {row.description}
                      </Link>
                      <div className="mt-1 flex flex-wrap items-center gap-1.5">
                        <span className="text-xs text-text-quaternary">
                          {next ? formatDaysUntil(next.dueDate, today) : "Sin próximas fechas"}
                        </span>
                        {status && (
                          <Badge variant="outline" className={status.className}>
                            {status.label}
                          </Badge>
                        )}
                        {rule.overdueCount > 0 && (
                          <Badge variant="outline" className={OVERDUE_COUNT_BADGE_CLASS_NAME}>
                            {formatOverdueCount(rule.overdueCount)}
                          </Badge>
                        )}
                      </div>
                    </div>

                    <div className="shrink-0 text-right">
                      <p
                        className={cn(
                          "text-sm font-semibold",
                          row.isIncome ? "text-emerald-400" : "text-red-400",
                        )}
                      >
                        {formatSignedCurrency(row.amount, row.isIncome, row.currencyCode)}
                      </p>
                      {next && (
                        <Button
                          type="button"
                          variant="outline"
                          size="sm"
                          className="mt-2"
                          onClick={() => setConfirming(next)}
                        >
                          Confirmar
                        </Button>
                      )}
                    </div>
                  </li>
                );
              })}
            </ul>
          )}
        </CardContent>
      </Card>

      <OccurrencePaymentModal
        occurrence={confirming}
        mode="confirm"
        onClose={() => setConfirming(null)}
      />
    </>
  );
}
