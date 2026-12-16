# 05: Omitir

Type: enhancement
Status: ready-for-agent

**What to build:** El usuario omite una Programada, Pendiente o Vencida, con una confirmación previa. También puede pasar directo de Confirmada a Omitida (borra la transacción) y de Omitida a Confirmada (abre el diálogo de pago), según C5.

**Blocked by:** 04 — Confirmar una ocurrencia.

- [x] Omitir una Programada (por adelantado, se guarda con la copia), una Pendiente o una Vencida la deja Omitida (gris), sin transacción.
- [x] Confirmación previa: "¿Omitir el vencimiento del 16/10? No se creará ninguna transacción."
- [x] Omitir una Confirmada pide confirmación ("¿Omitir el vencimiento del 16/10? Se eliminará el pago registrado y el saldo de la cuenta vuelve a como estaba.", o "el cobro" en un ingreso), hace soft delete de la transacción y la deja Omitida.
- [x] Confirmar una Omitida abre el diálogo de pago y la deja Confirmada con transacción.
- [x] No hay motivo de omisión (C6).
- [x] Acciones por estado en Próximos según la tabla de C5 (deshacer llega en el ticket 06).
- [x] Invalidación de cachés: `recurring` y `dashboard`; si se borra una transacción, también `transactions` y `accounts`. Se invalidan siempre las cuatro, porque la pantalla puede no saber si la ocurrencia ya estaba Confirmada.
- [x] Tests de integración de cada transición y del service del frontend.

Spec: `../spec.md`.
