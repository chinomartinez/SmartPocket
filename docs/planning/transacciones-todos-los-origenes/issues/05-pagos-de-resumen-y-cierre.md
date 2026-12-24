# 05: Pagos de resumen, y cerrar la deuda

Type: enhancement
Status: ready-for-agent

**What to build:** Pagás el resumen de la Visa desde la Caja de ahorro y el pago aparece como gasto en Transacciones, en los recientes y en los gastos del mes, con el ícono de tarjeta y un título con la tarjeta y el resumen. Al tocarlo, la app abre la tarjeta con los pagos de ese resumen. Con esto, las tres pantallas muestran todos los orígenes salvo los **ajustes de sistema**.

**Blocked by:** 04 — Transferencias (no hay dependencia funcional: comparten la forma de la fila, la función del título, la regla de orígenes y el escenario de los tests).

- [x] La regla de orígenes queda como "todos menos los ajustes de sistema": el **pago de resumen** aparece y suma como gasto en los **ingresos y gastos del mes**.
- [x] La fila trae el id de la tarjeta, el id del resumen, el nombre de la tarjeta y la descripción del resumen.
- [x] La fila muestra el ícono de tarjeta y un título con la tarjeta y el resumen, aunque el pago no tenga descripción.
- [x] Tocar la fila navega a Tarjetas con la tarjeta y el resumen en la URL; la página elige la tarjeta y abre los pagos de ese resumen. Al cerrarlo se quita el parámetro reemplazando la entrada del historial.
- [x] Transacciones no ofrece editar ni eliminar para esta fila.
- [x] Crear, editar y eliminar un pago de resumen, y editar el saldo de una cuenta, invalidan también `transactions`.
- [x] Tests de integración de las tres consultas con el escenario completo: aparecen y suman todos los orígenes menos el ajuste, y el total de la lista coincide con la tarjeta del mes. Tests de Vitest de la ruta y del título para este origen, y de la lectura de los parámetros de la URL si queda como función pura.
- [x] Se actualizan los dos primeros puntos de la "Deuda conocida" de `docs/planning/roadmap.md` y el estado del punto 1 de `docs/planning/recurring-events/observaciones-pendientes.md`.
- [x] Se actualiza también la nota de la sección 3.6 (dashboard) de `docs/planning/roadmap.md`, que repite que los recientes y la tarjeta del mes muestran solo las manuales.
- [x] Al volver a Transacciones desde la página dueña se conservan también la búsqueda y el orden (historia 23). Hoy se conservan solo la cuenta, el tipo y el período.
- [x] Se decide si se saca `Transaction.IsManualEntry`, que ninguna consulta usa desde el ticket 03. Es una columna calculada de la base: sacarla puede necesitar una migración. Decisión: se saca, con la migración `RemoveTransactionIsManualEntry`. Después se sacaron también `IsTransfer` e `IsSystemAdjustment`, que tampoco usaba ninguna consulta (migración `RemoveTransactionSourceFlags`). El origen se lee de `TransactionSourceId`. Las dos se aplican a mano en cada worktree.

Spec: `../spec.md`.
