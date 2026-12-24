# 03: Transacciones de una ocurrencia

Type: enhancement
Status: ready-for-agent

**What to build:** Confirmás Netflix y el pago aparece en Transacciones, en los recientes y en los gastos del mes de la cuenta, con el ícono de su categoría y una marca de recurrente. Al tocarlo, la app abre el detalle de la regla con el diálogo de editar el pago de esa ocurrencia. Desde Transacciones no se puede editar ni eliminar.

**Blocked by:** 02 — Fila compartida con origen, todavía solo con manuales.

- [x] La regla de orígenes incluye las **transacciones de una ocurrencia**: aparecen en la lista y en los recientes, y suman en los **ingresos y gastos del mes** (también en el mes anterior).
- [x] La fila trae el id de la regla y el vencimiento de la ocurrencia. El dueño se busca solo entre ocurrencias no eliminadas.
- [x] Una transacción de una regla eliminada que se conservó aparece como manual, sin dueño, y se edita desde Transacciones (H27 de recurrentes).
- [x] La fila muestra el ícono y el color de la categoría y una marca de recurrente.
- [x] Tocar la fila navega al detalle de la regla con el vencimiento en la URL; el detalle abre el diálogo de editar el pago de esa ocurrencia (H54), aunque no esté en el período del historial. Al cerrarlo se quita el parámetro reemplazando la entrada del historial, para que volver atrás no lo reabra. Recargar la URL abre el diálogo de nuevo.
- [x] Transacciones no ofrece editar ni eliminar para esta fila.
- [x] Tests de integración de las tres consultas con la transacción de una ocurrencia y con la de una regla eliminada. Tests de Vitest de la ruta y del título para este origen, y de la lectura del vencimiento de la URL si queda como función pura.
- [x] La nota de las historias 55 y 56 de `docs/planning/recurring-events/spec.md` dice que se cumplen del todo.

Spec: `../spec.md`.
