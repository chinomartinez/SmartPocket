# 13: Eliminar la regla

Type: enhancement
Status: ready-for-agent

**What to build:** El usuario elimina una regla. Si tiene pagos, se le avisa y elige entre conservar las transacciones como normales, eliminarlas también o cancelar la regla en lugar de eliminarla (H27).

**Blocked by:** 04 — Confirmar una ocurrencia; 10 — Detalle de la regla.

- [x] Acción "Eliminar" en Reglas y en el detalle.
- [x] Sin pagos: confirmación simple.
- [x] Con pagos: "Esta regla tiene N pagos registrados. Si solo querés que no vengan más, cancelala.", con las opciones conservar las transacciones, eliminar también las transacciones o cancelar la regla.
- [x] Conservar: las transacciones pasan a origen manual y se editan y eliminan desde Transacciones. La ocurrencia eliminada conserva su `TransactionId` como registro de dónde vino el pago (observaciones-pendientes.md, punto 4).
- [x] Eliminar también: soft delete de las transacciones; los saldos cambian.
- [x] En los dos casos, soft delete de la regla. Sus ocurrencias, también las Pendientes y Vencidas, quedan guardadas y se ocultan con la regla (decisión del usuario, 17/12/2026: la ocurrencia no tiene soft delete propio).
- [x] Se invalidan `recurring`, `transactions`, `accounts` y `dashboard`.
- [x] Tests de integración de las dos opciones y del desbloqueo en Transacciones.

Spec: `../spec.md`.
