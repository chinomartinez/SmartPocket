# 07: Confirmación automática

Type: enhancement
Status: ready-for-agent

**What to build:** Una regla con confirmación automática se confirma sola el día del vencimiento, con el monto planificado y la fecha de pago igual al vencimiento. Si ese día no se pudo procesar, queda Pendiente con la marca "No se pudo confirmar automáticamente" para que la confirme el usuario (H19, H21, ADR-0005).

**Blocked by:** 04 — Confirmar una ocurrencia; 06 — Deshacer.

- [x] Toggle de confirmación automática en el formulario, con la leyenda "Se confirma sola el día del vencimiento. Si ese día no se pudo, queda pendiente para que la confirmes vos".
- [x] El servicio de procesar vencimientos, si la fecha es hoy y la regla tiene confirmación automática, crea la ocurrencia Confirmada ("Confirmada por" automática) con su transacción. Esto vale también al crear una regla que vence hoy.
- [x] Si la fecha es anterior a hoy (procesada tarde), la crea Pendiente con la marca.
- [x] El job nunca toca una ocurrencia existente: después de deshacer, no la vuelve a confirmar, ni ese día ni después.
- [x] Lo resuelto por adelantado no se toca el día del vencimiento.
- [x] Sellos "Confirmada automáticamente" y "No se pudo confirmar automáticamente" en Próximos. El segundo se ve solo en una Pendiente o Vencida: confirmarla u omitirla a mano quita la marca, y deshacer no la vuelve a poner (decisión del 16/12/2026, en el registro de decisiones).
- [x] Tests de integración: mismo día, procesado tarde con marca, deshacer el mismo día (queda Pendiente sin marca y no se reconfirma), resuelta por adelantado.
- [x] Crear una regla con confirmación automática invalida también transactions, accounts y dashboard, porque si vence hoy ya creó su pago.

Spec: `../spec.md`.
