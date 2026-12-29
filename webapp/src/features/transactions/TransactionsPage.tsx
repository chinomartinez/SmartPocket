/**
 * Transactions Page
 * Página principal de gestión de transacciones. Con una transacción manual en la URL, abre su
 * diálogo.
 */

import { useState } from "react";
import { ManualTransactionFormModal } from "./manualForm/ManualTransactionFormModal";
import { TransactionFilters } from "./list/TransactionFilters";
import { TransactionList } from "./list/TransactionList";
import { useAccounts } from "@/api/services/accounts/useAccounts";
import { useLinkedTransaction } from "./useLinkedTransaction";
import { useTransactionFilters } from "./list/useTransactionFilters";
import { useTransactionList } from "@/api/services/transactions/useTransactions";
import type { TransactionRowDTO } from "@/api/services/transactions/transactionTypes";

// ============================================================================
// Component
// ============================================================================

export function TransactionsPage() {
  // ========================================================================
  // State
  // ========================================================================

  const [selectedTransactionId, setSelectedTransactionId] = useState<number | undefined>();
  const { linkedTransactionId, clearLink } = useLinkedTransaction();

  // ========================================================================
  // Data Fetching
  // ========================================================================

  // Obtener cuentas para el filtro
  const { data: accounts = [], isLoading: isLoadingAccounts } = useAccounts();

  // Inicializar filtros con la primera cuenta como default
  const defaultAccountId = accounts[0]?.id || 0;
  const { filters, handlers, request } = useTransactionFilters(defaultAccountId);

  // Obtener transacciones con filtros aplicados
  const {
    data: transactions = [],
    isLoading: isLoadingTransactions,
    error,
  } = useTransactionList(request);

  // ========================================================================
  // Handlers
  // ========================================================================

  // Al abrir otro diálogo se descarta el link: si su transacción no se pudo cargar, un reintento
  // la abriría encima de lo que se está cargando
  const handleOpenManual = (transaction: TransactionRowDTO) => {
    clearLink();
    setSelectedTransactionId(transaction.id);
  };

  const handleCloseModal = () => {
    setSelectedTransactionId(undefined);
    clearLink();
  };

  // ========================================================================
  // Render
  // ========================================================================

  const pageHeader = (
    <div className="mb-6 sm:mb-8">
      <h1 className="text-2xl font-bold text-foreground md:text-3xl">Transacciones</h1>
      <p className="mt-1 text-sm text-text-quaternary">
        Consulta y administra los movimientos de tus cuentas
      </p>
    </div>
  );

  // Loading state para cuentas (necesarias para inicializar filtros)
  if (isLoadingAccounts) {
    return (
      <div className="max-w-5xl mx-auto">
        {pageHeader}
        <div className="glass-card rounded-2xl border border-white/10 p-8 animate-pulse">
          <div className="h-8 bg-muted rounded w-1/3 mb-4" />
          <div className="h-40 bg-muted rounded" />
        </div>
      </div>
    );
  }

  // No accounts error
  if (!accounts.length) {
    return (
      <div className="max-w-5xl mx-auto">
        {pageHeader}
        <div className="glass-card rounded-2xl p-12 text-center">
          <div className="text-6xl mb-6">🏦</div>
          <h3 className="text-2xl font-semibold text-foreground mb-4">No hay cuentas</h3>
          <p className="text-text-quaternary">Crea una cuenta primero para ver transacciones</p>
        </div>
      </div>
    );
  }

  const openTransactionId = linkedTransactionId ?? selectedTransactionId;

  return (
    <div className="max-w-5xl mx-auto">
      {pageHeader}
      {/* Filtros de Transacciones */}
      <TransactionFilters filters={filters} handlers={handlers} accounts={accounts} />

      {/* Listado de Transacciones + Total */}
      <TransactionList
        transactions={transactions}
        isLoading={isLoadingTransactions}
        error={error}
        isIncome={filters.isIncome}
        orderBy={filters.orderBy}
        onOpenManual={handleOpenManual}
      />

      {/* Modal de edición de transacción */}
      {openTransactionId !== undefined && (
        <ManualTransactionFormModal
          transactionId={openTransactionId}
          open={true}
          onOpenChange={(open) => {
            if (!open) handleCloseModal();
          }}
        />
      )}
    </div>
  );
}
