# 04: Categoría elegida y sus transacciones

Type: enhancement
Status: ready-for-agent

**What to build:** Al tocar una fila del desglose, las barras pasan a mostrar solo esa categoría y abajo aparecen sus transacciones del período. Al tocar otro período se sigue en la misma categoría. Cada transacción lleva a la página donde se edita y, al volver atrás, el usuario sigue donde estaba.

**Blocked by:** 02 (Desglose por categoría), 03 (Abrir una transacción manual desde una URL).

- [x] La consulta de evolución acepta un grupo y un tipo: cambian los montos, no el rango de períodos. El gráfico muestra una sola serie.
- [x] La consulta de transacciones de un grupo recibe las cuentas, el período, el tipo y el grupo, y devuelve la misma fila que Transacciones, de la más nueva a la más vieja. Valida las cuentas y aplica la misma regla de qué se cuenta.
- [x] Funciona con una categoría, con "Transferencias" y con "Tarjeta de crédito", que muestra los pagos de resumen y no los consumos.
- [x] El panel muestra la categoría, el período y su monto. El selector Gastos / Ingresos no se ve.
- [x] "Todas las categorías" vuelve al desglose y conserva el período.
- [x] Cambiar entre Mes y Año conserva la categoría.
- [x] Si la categoría no tiene transacciones en el período, se muestra un mensaje.
- [x] Cada fila muestra su fecha y su cuenta, y lleva a la página dueña de su origen. La manual va a Transacciones con su diálogo abierto.
- [x] La categoría va en la URL: al volver atrás se recuperan el período y la categoría, con los datos al día. Al entrar desde el menú, empieza de cero.
- [x] Tests de integración: cada clase de grupo, la suma igual al monto del desglose, el rango de la evolución con un grupo, y transferencias con una y con las dos cuentas elegidas.
- [x] Tests de funciones puras: categoría en la URL, con valores inválidos.
- [x] Probado en tamaño de celular y de escritorio. Tests, lint y build en verde.

Spec: `../spec.md` (Categoría elegida; Ir a editar).
