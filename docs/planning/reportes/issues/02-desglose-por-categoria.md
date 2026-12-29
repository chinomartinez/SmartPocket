# 02: Desglose por categoría

Type: enhancement
Status: ready-for-agent

**What to build:** Debajo de la evolución, el usuario ve en qué se fue la plata del período elegido: una fila por categoría, de mayor a menor, con ícono, monto, porcentaje y una barra horizontal. Un selector cambia entre Gastos e Ingresos.

**Blocked by:** 01 (Evolución por mes y por año).

- [x] La consulta de desglose recibe las cuentas, el período (mes o año) y el tipo, y devuelve los grupos con su monto, de mayor a menor. Valida las cuentas igual que la evolución.
- [x] Cada transacción va a un solo grupo: su categoría si es manual o de una ocurrencia, "Transferencias" o "Tarjeta de crédito" (los pagos de resumen, en el período en que se pagaron).
- [x] Usa la misma regla de qué se cuenta que la evolución: la suma del desglose coincide con el total del panel.
- [x] El porcentaje de cada fila es sobre el total del tipo elegido, con un decimal.
- [x] El selector empieza en Gastos, cambia solo el desglose y no las barras, y su valor va en la URL.
- [x] "Transferencias" y "Tarjeta de crédito" usan los mismos íconos y colores que ya tienen en las filas de transacciones.
- [x] Si el período no tiene gastos o ingresos, se muestra un mensaje.
- [x] Editar una categoría actualiza el desglose, que muestra su nombre e ícono.
- [x] Tests de integración: agrupación por cada clase de grupo, orden, suma igual a la evolución, y transferencias con una y con las dos cuentas elegidas.
- [x] Tests de funciones puras: porcentajes y tipo en la URL.
- [x] Probado en tamaño de celular y de escritorio. Tests, lint y build en verde.

Spec: `../spec.md` (Desglose; Qué se cuenta).
