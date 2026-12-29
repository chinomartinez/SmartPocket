/**
 * Transacciones de la categoría elegida en el período, de la más nueva a la más vieja. Cada una lleva
 * a la página donde se edita.
 */

import type { ReportGroupTransactionsRequest } from "@/api/services/reports/reportTypes";
import { useReportGroupTransactions } from "@/api/services/reports/useReports";
import { TransactionRow } from "@/components/transactionRow/TransactionRow";
import { Skeleton } from "@/components/ui/skeleton";
import { ReportLoadError } from "../shared/ReportLoadError";

interface GroupTransactionsProps {
  request: ReportGroupTransactionsRequest;
  periodName: string;
}

export function GroupTransactions({ request, periodName }: GroupTransactionsProps) {
  const { data: transactions, error } = useReportGroupTransactions(request);

  return (
    <section aria-label={`Transacciones de ${periodName}`}>
      <h2 className="mb-3 text-base font-semibold text-foreground">Transacciones</h2>

      {transactions && transactions.length > 0 && (
        <ul className="space-y-2">
          {transactions.map((transaction) => (
            <li key={transaction.id} className="flex">
              <TransactionRow transaction={transaction} variant="list" showDate showAccount />
            </li>
          ))}
        </ul>
      )}
      {transactions?.length === 0 && (
        <p className="glass-card rounded-2xl px-4 py-10 text-center text-sm text-muted-foreground">
          No hay transacciones en este período.
        </p>
      )}
      {!transactions && (error ? <ReportLoadError error={error} /> : <GroupTransactionsSkeleton />)}
    </section>
  );
}

function GroupTransactionsSkeleton() {
  return (
    <div className="space-y-2">
      {[1, 2, 3].map((item) => (
        <Skeleton key={item} className="h-18 rounded-xl" />
      ))}
    </div>
  );
}
