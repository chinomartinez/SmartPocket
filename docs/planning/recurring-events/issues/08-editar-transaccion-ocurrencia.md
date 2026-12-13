# 08: Editar la transacción de una confirmada

Type: enhancement
Status: ready-for-agent

**What to build:** El usuario corrige el monto, la fecha de pago, la cuenta, la categoría o la descripción del pago de una Confirmada, desde la ocurrencia y con el mismo diálogo que al confirmar (H25, H31).

**Blocked by:** 04 — Confirmar una ocurrencia.

- [ ] Acción "Editar" en una Confirmada, que abre el diálogo de ocurrencia en modo editar, precargado con la transacción, y con el botón "Guardar cambios".
- [ ] Mismas validaciones que al confirmar: monto mayor a cero, fecha de pago no posterior a hoy, cuenta y categoría existentes, categoría del mismo tipo.
- [ ] Aviso de cambio de moneda.
- [ ] La copia de la plantilla y el vencimiento no cambian.
- [ ] Se invalidan `recurring`, `transactions`, `accounts` y `dashboard`.
- [ ] Tests de integración de la edición y sus validaciones.

Spec: `../spec.md`.
