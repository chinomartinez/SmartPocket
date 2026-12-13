# ADR-0005 — El job no omite ni confirma tarde

- **Estado:** Aceptado
- **Fecha:** 2026-12-13
- **Reemplaza:** ADR-0002
- **Contexto:** revisión del diseño de transacciones recurrentes (`docs/planning/recurring-events/revision-diseno.md`).

Se mantiene el disparador de ADR-0002 (job diario a las 00:10 más puesta al día al arrancar, y los GET no escriben), pero sin días de gracia. El job guarda los vencimientos del día como Pendientes, o como Confirmadas si la regla tiene confirmación automática y el vencimiento se procesa ese mismo día. Si se procesa un día después o más (servidor caído), queda Pendiente con la marca "No se pudo confirmar automáticamente". Nada pasa a Omitida solo. Se eligió así porque un pago no debe registrarse ni descartarse sin que el usuario lo vea: confirmar días tarde inventa un pago con una fecha que quizá no fue, y omitir solo esconde una deuda.

## Consecuencias

- El job nunca toca una ocurrencia que ya existe: solo confirma automáticamente al crearla por primera vez. Después de deshacer, no vuelve a confirmarla.
- Crear o editar una regla guarda en el momento el vencimiento de hoy, si todavía no estaba guardado, con la misma lógica que el job.
- Antes de editar una regla se guardan los vencimientos ya llegados que faltaban, para que conserven los datos viejos.
- Las Vencidas se acumulan hasta que el usuario las resuelve; por eso existe "Omitir todas las vencidas".
- La zona horaria es fija en la configuración.

## Opciones consideradas

- **Gracia de 7 días (ADR-0002).** La autoconfirmación funcionaba hasta 7 días tarde y después la ocurrencia se omitía sola. Se descartó por las razones de arriba.
