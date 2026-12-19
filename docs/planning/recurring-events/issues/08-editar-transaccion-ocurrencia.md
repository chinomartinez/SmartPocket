# 08: Editar la transacción de una confirmada

Type: enhancement
Status: ready-for-agent

**What to build:** El usuario corrige el monto, la fecha de pago, la cuenta, la categoría o la descripción del pago de una Confirmada, desde la ocurrencia y con el mismo diálogo que al confirmar (H25, H31).

**Blocked by:** 04 — Confirmar una ocurrencia.

- [x] Antes de empezar: hacer una sola vez el selector de cuenta con su ícono, el selector de categoría, el aviso de cambio de moneda y el estilo de las etiquetas (`LABEL_CLASS`), y usarlos en `OccurrenceConfirmModal`, `RecurringTransactionFormModal` y `RecurrencePatternFields`. No cambia el comportamiento (observaciones-pendientes.md, punto 8).
- [x] Acción "Editar" en una Confirmada, que abre el diálogo de ocurrencia en modo editar, precargado con la transacción, y con el botón "Guardar cambios". Al guardar, pasa a confirmada a mano y pierde el sello "Confirmada automáticamente" (decisión del 16/12/2026, en el registro de decisiones).
- [x] Mismas validaciones que al confirmar: monto mayor a cero, fecha de pago no posterior a hoy, cuenta y categoría existentes, categoría del mismo tipo.
- [x] Aviso de cambio de moneda.
- [x] La copia de la plantilla y el vencimiento no cambian.
- [x] Se invalidan `recurring`, `transactions`, `accounts` y `dashboard`.
- [x] Tests de integración de la edición y sus validaciones.

Spec: `../spec.md`.
