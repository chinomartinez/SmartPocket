# 03: Abrir una transacción manual desde una URL

Type: enhancement
Status: ready-for-agent

**What to build:** Transacciones abre el diálogo de una transacción manual a partir de un parámetro en la URL con su id, igual que ya hace Transferencias. Lo va a usar Reportes (04) para llevar a editar una transacción manual.

**Blocked by:** None (can start immediately).

- [x] Con el parámetro en la URL, Transacciones abre el diálogo de esa transacción aunque no entre en los filtros actuales. También al recargar la página.
- [x] Al cerrar el diálogo, el parámetro se quita reemplazando la entrada del historial: volver atrás no lo reabre.
- [x] Se conservan la búsqueda y el orden, que también viven en la URL.
- [x] Obtener por id responde 404 si la transacción no es manual. Hoy solo busca por id y no revisa el origen. Con test de integración.
- [x] Si la transacción no existe o no es manual, se quita el parámetro y el error lo avisa el manejo centralizado. Con otro error, el parámetro queda para que recargar vuelva a intentar.
- [x] La ruta con el parámetro se arma junto a las demás rutas de páginas dueñas.
- [x] En Transacciones y en los recientes del dashboard, tocar una fila manual sigue abriendo su diálogo en la misma pantalla.
- [x] Tests de funciones puras: armado de la ruta y lectura del parámetro, con valores inválidos.
- [x] Tests, lint y build en verde.

Spec: `../spec.md` (Ir a editar).
