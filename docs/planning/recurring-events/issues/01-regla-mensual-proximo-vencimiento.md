# 01: Registrar una regla mensual y ver su próximo vencimiento

Type: enhancement
Status: ready-for-agent

**What to build:** El usuario crea una regla mensual desde la página de Próximos, con cuenta, categoría, tipo, descripción, monto y primer vencimiento, y la ve listada con su próxima fecha. La moneda se deriva de la cuenta y el formulario valida los datos antes de guardar.

**Blocked by:** None (can start immediately).

- [ ] El usuario puede crear una regla mensual con un día y verla en Próximos.
- [ ] La lista muestra descripción, cuenta, categoría, monto y próximo vencimiento.
- [ ] El formulario rechaza cuenta o categoría inexistente, monto menor o igual a cero y primer vencimiento inválido.
- [ ] El calendario mensual calcula el próximo vencimiento y está cubierto por tests unitarios.
- [ ] El handler de creación está cubierto por tests, unitario o integración según su dependencia.
- [ ] Existen la ruta, la entrada del sidebar y el estado vacío de la página.
- [ ] No hay campo de moneda: se deriva de la cuenta.
