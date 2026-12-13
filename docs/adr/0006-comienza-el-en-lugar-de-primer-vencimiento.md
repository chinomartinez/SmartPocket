# ADR-0006 — "Comienza el" en lugar de primer vencimiento

- **Estado:** Aceptado
- **Fecha:** 2026-12-13
- **Reemplaza:** ADR-0003
- **Contexto:** revisión del diseño de transacciones recurrentes (`docs/planning/recurring-events/revision-diseno.md`).

Se mantiene el patrón estructurado de ADR-0003 (frecuencia, intervalo, días de la semana o del mes, fin; sin RRULE), pero la regla ya no guarda su primer vencimiento sino **"Comienza el"**: la fecha desde la que corre. En semanal y mensual es solo un límite, y el primer vencimiento es el primer día elegido a partir de esa fecha; en diaria y anual coincide con el primer vencimiento. Se eligió así porque obligar a que la fecha cayera en uno de los días elegidos generaba errores y cambios automáticos que el usuario no entendía.

## Consecuencias

- Nunca se generan fechas pasadas, ni al crear ni al editar. Las fechas que caen entre "Comienza el" y hoy no aparecen, pero cuentan para "después de N veces".
- El "cada N" se cuenta desde el primer vencimiento a partir de "Comienza el" ("cada 3 meses, día 16", comienza el 20/12 → 16/01, 16/04, 16/07). "Después de N veces" cuenta los vencimientos desde "Comienza el". La fecha de fin está incluida.
- Al editar, "Comienza el" viene con la fecha actual de la regla. Si no se toca, el conteo sigue igual (por ejemplo, extender cuotas sin mover el día); si se cambia, solo puede ser hoy o posterior, y reemplaza a la anterior.
- Un patrón que no genera ninguna fecha es un error y no se guarda.
- Límites: intervalo hasta 99 y cantidad hasta 1000.

## Opciones consideradas

- **Primer vencimiento obligatorio dentro del patrón (ADR-0003).** Se descartó por lo explicado arriba.
- **Reiniciar siempre el conteo al editar.** Se descartó: en una regla anual, extender el fin con "Comienza el" en hoy movía la fecha del vencimiento.
