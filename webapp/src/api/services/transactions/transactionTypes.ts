/**
 * Transaction Types
 * Tipos de datos para la gestión de transacciones
 */

import type { IconDTO } from "../shared/sharedTypes";

// ============================================================================
// Shared DTOs
// ============================================================================

/**
 * DTO para representar dinero con moneda
 * Alineado con MoneyDTO.cs del backend
 */
export interface MoneyDTO {
  amount: number;
  currencyCode: string;
}

/**
 * DTO para cuenta en la fila de transacción
 * Alineado con TransactionRowAccountDTO.cs del backend
 */
export interface TransactionRowAccountDTO {
  id: number;
  name: string;
  icon: IconDTO;
}

/**
 * DTO para categoría en la fila de transacción
 * Alineado con TransactionRowCategoryDTO.cs del backend
 */
export interface TransactionRowCategoryDTO {
  id: number;
  name: string;
  isIncome: boolean;
  icon: IconDTO;
}

// ============================================================================
// DTOs para Querys
// ============================================================================

/**
 * DTO para obtener una transacción por ID
 * Alineado con ManualTransactionGetByIdDTO.cs del backend
 */
export interface ManualTransactionGetByIdDTO {
  id: number;
  description?: string;
  accountMoney: MoneyDTO;
  effectiveDate: string; // YYYY-MM-DD (DateOnly)
  accountId: number;
  categoryId: number;
  isIncome: boolean;
}

/**
 * Lo que tienen todas las filas de transacción, sea cual sea su origen
 */
interface TransactionRowBaseDTO {
  id: number;
  account: TransactionRowAccountDTO;
  description?: string;
  effectiveDate: string; // YYYY-MM-DD (DateOnly)
  isIncome: boolean;
  money: MoneyDTO;
}

/**
 * Fila de una transacción manual: lleva categoría y no tiene dueño
 */
export interface ManualTransactionRowDTO extends TransactionRowBaseDTO {
  origin: "ManualEntry";
  category: TransactionRowCategoryDTO;
}

/**
 * Fila de una transacción de una ocurrencia: lleva categoría y su dueña es la ocurrencia,
 * identificada por regla + vencimiento
 */
export interface OccurrenceTransactionRowDTO extends TransactionRowBaseDTO {
  origin: "RecurringTransaction";
  category: TransactionRowCategoryDTO;
  occurrence: {
    recurringTransactionId: number;
    dueDate: string; // YYYY-MM-DD (DateOnly)
  };
}

/**
 * Fila de una transacción de una transferencia: no lleva categoría y su dueña es la transferencia.
 * `otherAccount` es la cuenta del otro lado: la de destino en el gasto y la de origen en el ingreso
 */
export interface TransferTransactionRowDTO extends TransactionRowBaseDTO {
  origin: "Transfer";
  transfer: {
    id: number;
    otherAccount: TransactionRowAccountDTO;
  };
}

/**
 * Fila de una transacción de un pago de resumen: es un gasto sin categoría ni descripción, y su
 * dueño es el resumen de la tarjeta
 */
export interface StatementPaymentTransactionRowDTO extends TransactionRowBaseDTO {
  origin: "CreditCardStatementPayment";
  statementPayment: {
    creditCardId: number;
    creditCardName: string;
    statementId: number;
    statementDescription: string;
  };
}

/**
 * Fila de transacción de la lista de Transacciones y de los recientes del dashboard,
 * discriminada por origen. Están todos los orígenes menos los ajustes de sistema.
 * Alineado con TransactionRowDTO.cs del backend
 */
export type TransactionRowDTO =
  | ManualTransactionRowDTO
  | OccurrenceTransactionRowDTO
  | TransferTransactionRowDTO
  | StatementPaymentTransactionRowDTO;

/**
 * Request para filtrar listado de transacciones
 * Alineado con TransactionListRequest.cs del backend
 */
export interface TransactionListRequest {
  accountId: number;
  isIncome: boolean;
  from: string; // YYYY-MM-DD (DateOnly)
  to: string; // YYYY-MM-DD (DateOnly)
  search?: string;
}

// ============================================================================
// DTOs para Mutations
// ============================================================================

/**
 * Comando para crear una transacción
 * Alineado con ManualTransactionCreateCommand.cs del backend
 */
export interface ManualTransactionCreateCommand {
  accountId: number;
  categoryId: number;
  amount: number;
  effectiveDate: string; // YYYY-MM-DD (DateOnly)
  description?: string;
  isIncome: boolean;
}

/**
 * Comando para actualizar una transacción
 * Extensión de ManualTransactionCreateCommand con id
 */
export interface ManualTransactionUpdateCommand extends ManualTransactionCreateCommand {
  id: number;
}

/**
 * Respuesta al crear una transacción
 * Alineado con ManualTransactionCreateResponse del backend
 */
export interface ManualTransactionCreateResponse {
  id: number;
}
