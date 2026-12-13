# 05: Omitir

Type: enhancement
Status: ready-for-agent

**What to build:** El usuario omite una Programada, Pendiente o Vencida, con una confirmación previa. También puede pasar directo de Confirmada a Omitida (borra la transacción) y de Omitida a Confirmada (abre el diálogo de pago), según C5.

**Blocked by:** 04 — Confirmar una ocurrencia.

- [ ] Omitir una Programada (por adelantado, se guarda con la copia), una Pendiente o una Vencida la deja Omitida (gris), sin transacción.
- [ ] Confirmación previa: "¿Omitir el vencimiento del 16/10? No se creará ninguna transacción."
- [ ] Omitir una Confirmada pide confirmación, hace soft delete de la transacción y la deja Omitida.
- [ ] Confirmar una Omitida abre el diálogo de pago y la deja Confirmada con transacción.
- [ ] No hay motivo de omisión (C6).
- [ ] Acciones por estado en Próximos según la tabla de C5 (deshacer llega en el ticket 06).
- [ ] Invalidación de cachés: `recurring` y `dashboard`; si se borra una transacción, también `transactions` y `accounts`.
- [ ] Tests de integración de cada transición y del service del frontend.

Spec: `../spec.md`.
