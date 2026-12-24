# 02: Fila compartida con origen, todavía solo con manuales

Type: enhancement
Status: ready-for-agent

**What to build:** La lista de Transacciones y los recientes del dashboard muestran la misma fila, que ya sabe de qué **origen** es cada transacción. Las tres consultas (lista, recientes e **ingresos y gastos del mes**) usan una sola regla de qué orígenes se incluyen. Por ahora esa regla incluye solo las **transacciones manuales**, así que la app se ve igual que antes; los tickets 03 a 05 le suman orígenes.

**Blocked by:** 01 — Renombres a Manual* y Recientes en el Dashboard.

- [x] La lista y los recientes devuelven la misma fila, con una proyección compartida: el origen, la categoría nullable y un lugar para los datos del dueño, distinto según el origen (forma discriminada por origen). La manual no tiene dueño.
- [x] Las tres consultas usan la misma regla de orígenes incluidos; hoy, solo manuales. Cambiarla es tocar un solo lugar.
- [x] La fila de transacción (ícono, color y título según el origen) va en los componentes compartidos y la usan Transacciones y los recientes del dashboard. El título y el ícono salen de una función pura.
- [x] La función de `router/` que decide a dónde ir desde una fila existe y, para la manual, devuelve "sin ruta": tocarla abre su diálogo en la misma pantalla, como hoy.
- [x] Tests de integración de las tres consultas sobre SQLite en memoria, con el escenario de la spec: una cuenta con una transacción de cada origen. Con la regla de hoy, comprueban que solo aparecen y suman las manuales, y que el total de la lista para un tipo y un mes coincide con la tarjeta del mes.
- [x] Tests de Vitest de la función del título y del ícono y de la función de `router/` para la manual.

Spec: `../spec.md` (Fila compartida, Frontend y Testing Decisions).
