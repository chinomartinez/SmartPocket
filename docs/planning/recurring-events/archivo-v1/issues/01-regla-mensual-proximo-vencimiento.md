# 01: Registrar una regla mensual y ver su próximo vencimiento

Type: enhancement
Status: ready-for-agent

**What to build:** El usuario crea una regla mensual desde la página de Próximos, con cuenta, categoría, tipo, descripción, monto y primer vencimiento, y la ve listada con su próxima fecha. La moneda se deriva de la cuenta y el formulario valida los datos antes de guardar.

**Blocked by:** None (can start immediately).

- [x] El usuario puede crear una regla mensual con un día y verla en Próximos.
- [x] La lista muestra descripción, cuenta, categoría, monto y próximo vencimiento.
- [x] El formulario rechaza cuenta o categoría inexistente, monto menor o igual a cero y primer vencimiento inválido.
- [x] El calendario mensual calcula el próximo vencimiento y está cubierto por tests unitarios.
- [x] El handler de creación está cubierto por tests, unitario o integración según su dependencia.
- [x] Existen la ruta, la entrada del sidebar y el estado vacío de la página.
- [x] No hay campo de moneda: se deriva de la cuenta.
