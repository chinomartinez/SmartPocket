/**
 * Moneda y cuentas elegidas en Reportes, en localStorage: se recuerdan entre visitas. Es null
 * mientras no se haya elegido nada.
 */

import { useState } from "react";
import { parseReportAccountsChoice, type ReportAccountsChoice } from "./reportAccounts";

const STORAGE_KEY = "smartpocket.reports.accounts";

export function useReportAccountsChoice() {
  const [choice, setChoice] = useState(() =>
    parseReportAccountsChoice(localStorage.getItem(STORAGE_KEY)),
  );

  const updateChoice = (next: ReportAccountsChoice) => {
    setChoice(next);
    localStorage.setItem(STORAGE_KEY, JSON.stringify(next));
  };

  return [choice, updateChoice] as const;
}
