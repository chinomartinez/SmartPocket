# 07: Confirmación automática

Type: enhancement
Status: ready-for-agent

**What to build:** Una regla con confirmación automática se confirma sola el día del vencimiento, con el monto planificado y la fecha de pago igual al vencimiento. Si ese día no se pudo procesar, queda Pendiente con la marca "No se pudo confirmar automáticamente" para que la confirme el usuario (H19, H21, ADR-0005).

**Blocked by:** 04 — Confirmar una ocurrencia; 06 — Deshacer.

- [ ] Toggle de confirmación automática en el formulario, con la leyenda "Se confirma sola el día del vencimiento. Si ese día no se pudo, queda pendiente para que la confirmes vos".
- [ ] El servicio de procesar vencimientos, si la fecha es hoy y la regla tiene confirmación automática, crea la ocurrencia Confirmada ("Confirmada por" automática) con su transacción. Esto vale también al crear una regla que vence hoy.
- [ ] Si la fecha es anterior a hoy (procesada tarde), la crea Pendiente con la marca.
- [ ] El job nunca toca una ocurrencia existente: después de deshacer, no la vuelve a confirmar, ni ese día ni después.
- [ ] Lo resuelto por adelantado no se toca el día del vencimiento.
- [ ] Sellos "Confirmada automáticamente" y "No se pudo confirmar automáticamente" en Próximos.
- [ ] Tests de integración: mismo día, procesado tarde con marca, deshacer el mismo día (queda Pendiente sin marca y no se reconfirma), resuelta por adelantado.

Spec: `../spec.md`.
