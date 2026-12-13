# 06: Deshacer

Type: enhancement
Status: ready-for-agent

**What to build:** El usuario deshace una Confirmada o una Omitida. Vuelve a Pendiente si su fecha ya llegó, o a Programada si todavía no llegó. Si la regla ya no genera esa fecha, desaparece, con un aviso previo (H36, C10).

**Blocked by:** 05 — Omitir.

- [ ] Deshacer una Confirmada pide confirmación y hace soft delete de la transacción.
- [ ] Si el vencimiento ya llegó, la ocurrencia vuelve a Pendiente y conserva su fila y su copia.
- [ ] Si el vencimiento no llegó, se borra la fila: vuelve a ser Programada o, si la regla ya no genera esa fecha, desaparece. En ese caso, el aviso previo dice "Esta fecha ya no está en la regla; al deshacer, desaparece."
- [ ] Deshacer no agrega ni quita la marca "No se pudo confirmar automáticamente" (C13).
- [ ] Acciones completas por estado en Próximos: Confirmada → editar (ticket 08), omitir y deshacer; Omitida → confirmar y deshacer.
- [ ] Invalidación de cachés según corresponda.
- [ ] Tests de integración: deshacer pasada y futura, Confirmada y Omitida, y una fecha que la regla ya no genera.

Spec: `../spec.md`.
