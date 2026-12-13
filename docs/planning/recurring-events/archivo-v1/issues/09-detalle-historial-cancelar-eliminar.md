# 09: Detalle, historial, cancelar y eliminar

Type: enhancement
Status: ready-for-agent

**What to build:** El usuario abre el detalle de una regla y ve su configuración, el próximo vencimiento, las pendientes o vencidas y el historial de confirmadas y omitidas con su origen y motivo. Puede cancelar la regla para que deje de proyectar o eliminarla conservando las transacciones ya creadas.

**Blocked by:** 04 — Confirmar una ocurrencia y registrar la transacción.

- [ ] El detalle muestra la regla, el próximo vencimiento, las pendientes o vencidas y el historial.
- [ ] El historial muestra estado, fecha, monto, origen manual o automático y motivo de omisión.
- [ ] Cancelar detiene la proyección y conserva el historial; las pendientes anteriores siguen accionables.
- [ ] Eliminar hace soft delete de la regla y conserva las transacciones.
- [ ] Las reglas canceladas o completadas se encuentran con el filtro correspondiente.
- [ ] Los handlers y la UI están cubiertos por tests.
