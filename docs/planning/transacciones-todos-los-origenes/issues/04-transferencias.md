# 04: Transferencias

Type: enhancement
Status: ready-for-agent

**What to build:** Transferís $600.000 de la Caja de ahorro al broker. En la Caja aparece un gasto "A Broker" y en el broker un ingreso "Desde Caja de ahorro", en Transacciones, en los recientes y en los ingresos y gastos del mes de cada cuenta. Al tocar cualquiera de los dos, la app abre Transferencias con esa transferencia.

**Blocked by:** 03 — Transacciones de una ocurrencia (no hay dependencia funcional: comparten la forma de la fila, la función del título, la regla de orígenes y el escenario de los tests).

- [x] La regla de orígenes incluye las **transferencias**. Cada una de sus dos transacciones aparece en su cuenta, como gasto en la de origen y como ingreso en la de destino, y suma en los **ingresos y gastos del mes** de esa cuenta.
- [x] La fila trae el id de la transferencia y la otra cuenta (id, nombre e ícono).
- [x] La fila muestra el ícono y el color de transferencia y el título con la otra cuenta: "A <cuenta>" en el gasto y "Desde <cuenta>" en el ingreso.
- [x] Tocar la fila navega a Transferencias con el id en la URL; la página abre el diálogo de esa transferencia, que la carga por id, aunque no entre en sus filtros. Al cerrarlo se quita el parámetro reemplazando la entrada del historial.
- [x] Transacciones no ofrece editar ni eliminar para esta fila.
- [x] Crear, editar y eliminar una transferencia invalidan también `transactions`.
- [x] Tests de integración de las tres consultas con una transferencia, mirando las dos cuentas. Tests de Vitest de la ruta y de los dos títulos, y de la lectura del id de la URL si queda como función pura.

Spec: `../spec.md`.
