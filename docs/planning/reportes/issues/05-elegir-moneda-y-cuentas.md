# 05: Elegir moneda y cuentas

Type: enhancement
Status: ready-for-agent

**What to build:** El usuario elige la moneda y después una o varias cuentas de esa moneda. Toda la pantalla Reportes usa esa selección, que se recuerda entre visitas.

**Blocked by:** 01 (Evolución por mes y por año).

- [x] Empieza con todas las cuentas en la moneda de la cuenta principal.
- [x] Al cambiar de moneda quedan elegidas todas las cuentas de esa moneda. Nunca se mezclan monedas.
- [x] Si todas las cuentas son de la misma moneda, el selector de moneda no se muestra.
- [x] No se puede dejar la selección sin ninguna cuenta.
- [x] La moneda y las cuentas se guardan en localStorage. "Todas" se guarda como tal: una cuenta nueva de esa moneda entra sola.
- [x] Una cuenta o una moneda guardada que ya no existe se ignora. Si no queda ninguna, se vuelve a la selección inicial.
- [x] Al cambiar la selección se conservan el período y la categoría, si hay una elegida. Si el período queda fuera del rango, se elige el actual.
- [x] Al elegir una sola de las cuentas de una transferencia, la transferencia pasa a contar; con las dos, no cuenta.
- [x] Los montos se muestran con el símbolo de la moneda elegida.
- [x] Tests de funciones puras: resolver la selección a partir de lo guardado y de las cuentas que existen, y el período fuera de rango.
- [x] Probado con cuentas en pesos y en dólares, y en tamaño de celular y de escritorio. Tests, lint y build en verde.

Spec: `../spec.md` (Moneda y cuentas; Frontend).
