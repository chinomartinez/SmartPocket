/**
 * Reports Page
 * Cómo vienen los ingresos, los gastos y el ahorro, por mes o por año, en una sola moneda
 */

import { Link } from "react-router-dom";
import { useAccounts } from "@/api/services/accounts/useAccounts";
import { Button } from "@/components/ui/button";
import { ROUTES } from "@/router/routes";
import { resolveReportAccounts } from "./accounts/reportAccounts";
import { ReportAccountsSelector } from "./accounts/ReportAccountsSelector";
import { useReportAccountsChoice } from "./accounts/useReportAccountsChoice";
import { ReportContent, ReportContentSkeleton } from "./ReportContent";
import { ReportLoadError } from "./shared/ReportLoadError";
import { ReportMessage } from "./shared/ReportMessage";

export function ReportsPage() {
  return (
    <div className="mx-auto max-w-5xl">
      <div className="mb-6 sm:mb-8">
        <h1 className="text-2xl font-bold text-foreground md:text-3xl">Reportes</h1>
        <p className="mt-1 text-sm text-text-quaternary">Cuánto entró, cuánto salió y cuánto ahorraste</p>
      </div>
      <ReportsPageContent />
    </div>
  );
}

function ReportsPageContent() {
  const { data: accounts, error } = useAccounts();
  const [choice, setChoice] = useReportAccountsChoice();

  if (!accounts) return error ? <ReportLoadError error={error} /> : <ReportContentSkeleton />;

  const selection = resolveReportAccounts(accounts, choice);

  if (!selection) {
    return (
      <ReportMessage
        title="No hay cuentas"
        description="Creá una cuenta y registrá tus transacciones para ver tus reportes."
        action={
          <Button asChild>
            <Link to={ROUTES.ACCOUNTS}>Ir a Cuentas</Link>
          </Button>
        }
      />
    );
  }

  return (
    <div className="space-y-4 md:space-y-6">
      <ReportAccountsSelector accounts={accounts} selection={selection} onChange={setChoice} />
      <ReportContent {...selection} />
    </div>
  );
}
