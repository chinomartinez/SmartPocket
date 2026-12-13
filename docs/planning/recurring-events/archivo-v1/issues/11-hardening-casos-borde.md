# 11: Hardening de casos borde

Type: enhancement
Status: ready-for-agent

**What to build:** Se cierran los casos límite del módulo: validaciones del patrón, ajustes de fin de mes y bisiesto, reglas inactivas por cuenta o categoría eliminada, borde de zona horaria, idempotencia del job y autoconfirmación perdida. Cada caso tiene su test de regresión.

**Blocked by:** 01 a 10.

- [ ] Un primer vencimiento fuera de los días elegidos devuelve un error de validación.
- [ ] Un fin anterior al inicio o una cantidad menor a uno devuelve un error.
- [ ] Mensual con día 31 y con días 30 y 31 en febrero ajustan y deduplican correctamente.
- [ ] Anual con 29 de febrero cae el 28 en años no bisiestos y vuelve al 29 en bisiestos.
- [ ] Una cuenta o categoría eliminada deja la regla inactiva, sin proyección ni autoconfirmación.
- [ ] Un vencimiento del 16 no se adelanta al 15 por la zona horaria.
- [ ] El job es idempotente y una autoconfirmación perdida por más de la gracia queda Omitida.
- [ ] Cada caso borde tiene su test de regresión.
