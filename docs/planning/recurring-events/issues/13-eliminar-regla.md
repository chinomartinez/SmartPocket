# 13: Eliminar la regla

Type: enhancement
Status: ready-for-agent

**What to build:** El usuario elimina una regla. Si tiene pagos, se le avisa y elige entre conservar las transacciones como normales, eliminarlas también o cancelar la regla en lugar de eliminarla (H27).

**Blocked by:** 04 — Confirmar una ocurrencia; 10 — Detalle de la regla.

- [ ] Acción "Eliminar" en Reglas y en el detalle.
- [ ] Sin pagos: confirmación simple.
- [ ] Con pagos: "Esta regla tiene N pagos registrados. Si solo querés que no vengan más, cancelala.", con las opciones conservar las transacciones, eliminar también las transacciones o cancelar la regla.
- [ ] Conservar: las transacciones pasan a origen manual y se editan y eliminan desde Transacciones. La ocurrencia eliminada conserva su `TransactionId` como registro de dónde vino el pago (observaciones-pendientes.md, punto 4).
- [ ] Eliminar también: soft delete de las transacciones; los saldos cambian.
- [ ] En los dos casos, soft delete de la regla y de sus ocurrencias, también las Pendientes y Vencidas.
- [ ] Se invalidan `recurring`, `transactions`, `accounts` y `dashboard`.
- [ ] Tests de integración de las dos opciones y del desbloqueo en Transacciones.

Spec: `../spec.md`.
