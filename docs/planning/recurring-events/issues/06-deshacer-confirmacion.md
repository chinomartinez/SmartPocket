# 06: Deshacer una confirmación

Type: enhancement
Status: ready-for-agent

**What to build:** El usuario deshace una confirmación. La transacción asociada se elimina con soft delete y la ocurrencia vuelve a Pendiente si está dentro de la gracia, o a Omitida si ya pasó.

**Blocked by:** 04 — Confirmar una ocurrencia y registrar la transacción.

- [ ] Deshacer una Confirmada elimina la transacción con soft delete.
- [ ] La ocurrencia vuelve a Pendiente dentro de la gracia y a Omitida fuera de ella.
- [ ] El balance se recalcula sin la transacción.
- [ ] La UI pide confirmación explícita y refleja el nuevo estado.
- [ ] El handler está cubierto por tests.
