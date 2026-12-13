# 04: Confirmar una ocurrencia y registrar la transacción

Type: enhancement
Status: ready-for-agent

**What to build:** El usuario confirma una ocurrencia Pendiente con el monto y la fecha reales; se crea una transacción, se actualiza el balance de la cuenta y la ocurrencia queda Confirmada con origen manual.

**Blocked by:** 03 — Materializar ocurrencias al vencer y mostrar estados.

- [ ] Confirmar una Pendiente con monto mayor a cero y fecha no futura crea la transacción.
- [ ] La transacción tiene origen recurrente, cuenta, categoría, tipo y descripción de la ocurrencia.
- [ ] El balance de la cuenta refleja la transacción.
- [ ] La ocurrencia pasa a Confirmada con origen manual.
- [ ] El diálogo precarga el monto planificado y permite editarlo, junto con la fecha.
- [ ] Se invalidan las cachés de recurrentes, transacciones, cuentas y dashboard.
- [ ] El handler y el service están cubiertos por tests.
