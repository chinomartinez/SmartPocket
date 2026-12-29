# 01: Evolución por mes y por año

Type: enhancement
Status: ready-for-agent

**What to build:** Reportes deja de ser una página vacía. Muestra barras de ingresos y gastos por mes o por año, de todas las cuentas en la moneda de la cuenta principal. Al tocar la columna de un período, un panel fijo muestra sus ingresos, sus gastos y su ahorro.

**Blocked by:** None (can start immediately).

**Qué se cuenta**

- [x] La consulta de evolución recibe las cuentas y la agrupación (mes o año) y devuelve todos los períodos, desde el de la primera transacción de esas cuentas hasta el actual, con los vacíos en cero. "Hoy" sale de la zona horaria configurada. Los montos se suman en la base.
- [x] Cuentan todas las transacciones menos los ajustes de sistema, con la regla que ya comparten Transacciones y el dashboard.
- [x] Una transferencia entre dos cuentas elegidas no cuenta. Si la otra cuenta no está elegida, cuenta como gasto o como ingreso según el lado. La regla queda en un solo lugar, para que la usen también el desglose (02) y las transacciones de una categoría (04).
- [x] La consulta rechaza una lista de cuentas vacía, cuentas inexistentes y cuentas de distinta moneda.

**Pantalla**

- [x] Al entrar está elegido "Mes" con el mes actual. Al pasar a "Año" se elige el año actual y, al volver a "Mes", el mes actual.
- [x] Se ven 5 períodos en el celular y 12 en escritorio, con scroll hacia atrás hasta la primera transacción. El período elegido se ve al abrir.
- [x] La escala usa el valor más alto entre los períodos a la vista.
- [x] Cada columna es un botón de todo el alto, se puede elegir con el teclado y su nombre accesible incluye el período y sus montos.
- [x] El panel muestra el ahorro con monto y porcentaje sobre los ingresos, con un decimal. Un ahorro negativo se ve como negativo; sin ingresos, el porcentaje es "—".
- [x] El gráfico es un componente propio con HTML y CSS. Recibe períodos con etiqueta y series, y el período elegido, y avisa cuál se tocó. No recibe tipos de la API, y el resto de la pantalla no depende de cómo se dibuja.
- [x] La agrupación y el período van en la URL y reemplazan la entrada del historial. Un valor inválido se reemplaza por el inicial.
- [x] Hay mensajes para "sin cuentas" y "sin transacciones".

**Datos al día y tests**

- [x] Reportes tiene su propia clave de caché, que se invalida en toda mutación que hoy invalida `dashboard`.
- [x] Tests de integración de la consulta: cada origen, por mes y por año, períodos vacíos, rango, transferencias con una y con las dos cuentas elegidas, y rechazos.
- [x] Tests de funciones puras: estado de la URL, ahorro y porcentaje, y escala, incluido el caso de todos en cero.
- [x] Probado en tamaño de celular y de escritorio. Tests, lint y build en verde.

Spec: `../spec.md` (Evolución; Qué se cuenta; Frontend; Caché).
