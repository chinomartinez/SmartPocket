/**
 * Panel fijo con los ingresos, los gastos y el ahorro del período elegido.
 */

import { formatCurrency, formatPercent } from "@/utils/formatters";
import { cn } from "@/utils/utils";
import { getSavings } from "../shared/reportAmounts";

interface PeriodSummaryProps {
  periodName: string;
  income: number;
  expense: number;
  currencyCode: string;
}

export function PeriodSummary({ periodName, income, expense, currencyCode }: PeriodSummaryProps) {
  const savings = getSavings(income, expense);

  return (
    <section aria-label={`Resumen de ${periodName}`} className="glass-card rounded-2xl p-4 md:p-6">
      <h2 className="mb-3 text-base font-semibold text-foreground">{periodName}</h2>

      <dl className="space-y-2 sm:grid sm:grid-cols-3 sm:gap-4 sm:space-y-0">
        <SummaryItem label="Ingresos">
          <span className="text-emerald-400">{formatCurrency(income, currencyCode)}</span>
        </SummaryItem>
        <SummaryItem label="Gastos">
          <span className="text-red-400">{formatCurrency(expense, currencyCode)}</span>
        </SummaryItem>
        <SummaryItem label="Ahorro">
          {/* En rojo se confundiría con Gastos, que está al lado */}
          <span className={cn(savings.amount < 0 ? "text-amber-400" : "text-sp-blue-400")}>
            {formatCurrency(savings.amount, currencyCode)}
          </span>{" "}
          <span className="ml-1 text-sm font-medium text-muted-foreground">
            {formatPercent(savings.ratio)}
          </span>
        </SummaryItem>
      </dl>
    </section>
  );
}

function SummaryItem({ label, children }: { label: string; children: React.ReactNode }) {
  return (
    <div className="flex items-baseline justify-between gap-4 sm:block">
      <dt className="text-sm text-muted-foreground">{label}</dt>
      <dd className="text-lg font-bold sm:text-xl md:text-2xl">{children}</dd>
    </div>
  );
}
