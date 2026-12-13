# 04: Confirmar una ocurrencia

Type: enhancement
Status: ready-for-agent

**What to build:** El usuario confirma una Pendiente, una Vencida o, por adelantado, una Programada, en un diálogo precargado con la copia de la plantilla. Se crea la transacción y los saldos, Transacciones y el dashboard se actualizan en el momento. La transacción de una ocurrencia no se puede editar ni eliminar desde Transacciones.

**Blocked by:** 03 — Ocurrencias al vencer.

- [ ] Diálogo de ocurrencia en modo confirmar: monto, fecha de pago (hoy por defecto, no posterior a hoy), cuenta, categoría del mismo tipo y descripción, precargados con la copia (H22, H26, H31).
- [ ] Aviso de cambio de moneda al elegir otra cuenta (H3). Botón "Registrar pago" o "Registrar cobro" según el tipo.
- [ ] Confirmar crea la transacción con el origen nuevo "transacción recurrente" (valor nuevo del enum y fila en la tabla de orígenes), con categoría, mediante un factory propio. La ocurrencia queda Confirmada, con "Confirmada por" manual.
- [ ] Confirmar una Programada guarda la ocurrencia en ese momento, con la copia, ya Confirmada (H20). Se valida que la fecha sea una Programada de la línea de tiempo.
- [ ] La acción identifica la ocurrencia por regla + vencimiento.
- [ ] Validaciones: monto mayor a cero, fecha de pago no posterior a hoy, cuenta y categoría existentes, categoría del mismo tipo que la de la copia.
- [ ] El backend rechaza editar o eliminar desde Transacciones una transacción que pertenece a una ocurrencia de una regla no eliminada, y la pantalla de Transacciones oculta esas acciones (H25).
- [ ] Se invalidan las cachés `recurring`, `transactions`, `accounts` y `dashboard`.
- [ ] Próximos muestra la Confirmada (verde) en su fecha con el monto real, también si se confirmó por adelantado.
- [ ] Tests de integración: confirmar una Pendiente, una Vencida y una Programada; validaciones; bloqueo desde Transacciones. Service del frontend.

Spec: `../spec.md`.
