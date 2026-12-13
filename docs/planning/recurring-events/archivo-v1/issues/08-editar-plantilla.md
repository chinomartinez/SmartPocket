# 08: Editar la plantilla sin reescribir el pasado

Type: enhancement
Status: ready-for-agent

**What to build:** El usuario edita monto, descripción, cuenta, categoría, tipo, patrón, fin y autoconfirmación. Las ocurrencias Pendientes y futuras siguen a la plantilla; las Confirmadas y Omitidas quedan congeladas. Antes de aplicar el cambio, el sistema congela el pasado con la plantilla vieja.

**Blocked by:** 04 — Confirmar una ocurrencia y registrar la transacción.

- [ ] Editar monto, descripción, cuenta, categoría o tipo actualiza las Pendientes y las futuras, no las Confirmadas ni las Omitidas.
- [ ] Antes de guardar, el pasado se congela con la plantilla vieja.
- [ ] Cambiar el patrón con una Pendiente del período la reemplaza como Omitida por reemplazo y el patrón nuevo rige ese período.
- [ ] Si la última ocurrencia está Confirmada u Omitida, el patrón nuevo rige desde el próximo período.
- [ ] El fin no puede excluir una ocurrencia ya materializada.
- [ ] El update, el congelamiento y el cambio de patrón están cubiertos por tests.
