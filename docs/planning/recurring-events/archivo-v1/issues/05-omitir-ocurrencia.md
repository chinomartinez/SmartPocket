# 05: Omitir una ocurrencia

Type: enhancement
Status: ready-for-agent

**What to build:** El usuario omite una ocurrencia Pendiente con una confirmación explícita. La ocurrencia queda Omitida con motivo manual y no se crea ninguna transacción ni cambia el balance.

**Blocked by:** 03 — Materializar ocurrencias al vencer y mostrar estados.

- [ ] Omitir una Pendiente pide confirmación y la deja Omitida con motivo manual.
- [ ] No se crea transacción ni cambia el balance.
- [ ] La acción solo está disponible para ocurrencias Pendientes.
- [ ] La lista y el detalle reflejan el nuevo estado.
- [ ] El handler y la acción de la UI están cubiertos por tests.
