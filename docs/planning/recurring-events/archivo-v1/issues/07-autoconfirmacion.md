# 07: Autoconfirmación

Type: enhancement
Status: ready-for-agent

**What to build:** El usuario puede prender la autoconfirmación en una regla. Al vencer, dentro de la gracia, la ocurrencia se confirma sola, se crea la transacción con la fecha de vencimiento y queda marcada como confirmada automáticamente. Si el sistema se pierde la gracia, no inventa el pago: queda Omitida para revisión manual.

**Blocked by:** 04 — Confirmar una ocurrencia y registrar la transacción.

- [ ] El formulario permite prender y apagar la autoconfirmación; por defecto está apagada.
- [ ] Al vencer dentro de la gracia, la ocurrencia se confirma y crea la transacción con fecha de vencimiento.
- [ ] La ocurrencia queda Confirmada con origen automático y la UI lo muestra.
- [ ] Deshacer una confirmación automática funciona igual que una manual.
- [ ] Si el job se pierde la gracia, la ocurrencia queda Omitida con motivo de gracia vencida.
- [ ] Apagar el flag afecta solo a los vencimientos futuros.
- [ ] El evaluador y el toggle están cubiertos por tests.
