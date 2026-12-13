# 01: Adaptar lo hecho a "Comienza el"

Type: enhancement
Status: ready-for-agent

**What to build:** Lo implementado en los tickets 01 y 02 de `archivo-v1/` (crear una regla, listar reglas, calcular el patrón y el preview) queda alineado con la revisión. El usuario crea la regla con "Comienza el" en lugar de un primer vencimiento, el tipo sale de la categoría y el formulario se comporta como deciden H5, H11, H15, H16/H34, H32 y la pasada de coherencia.

- **Se reutiliza:** la entidad de la regla y su configuración, el calendario como función pura y sus tests (fin de mes, bisiesto, días que colapsan), el validador del patrón, crear, listar, el preview, el reloj del usuario, los campos del patrón con los chips de días del mes y "+ Agregar día", y el service y los hooks del frontend.
- **Se cambia:** lo que listan los criterios.
- **Se agrega:** el aviso de cambio de moneda en el formulario (H3).

**Blocked by:** None (can start immediately)

- [ ] La regla guarda "Comienza el" en lugar del primer vencimiento, con una migración que conserva los datos existentes.
- [ ] La regla ya no guarda el tipo: sale de la categoría (H2). La migración quita el campo y el listado lo calcula desde la categoría.
- [ ] Semanal y mensual: el primer vencimiento es el primer día elegido a partir de "Comienza el". Diaria y anual: "Comienza el" es el primer vencimiento. Única: el campo se llama "Fecha" (H5).
- [ ] El "cada N" se cuenta desde el primer vencimiento (H12). "Después de N veces" cuenta los vencimientos desde "Comienza el" (H35). "Termina el" está incluido (H13).
- [ ] "Comienza el" no puede ser anterior a hoy (H6). Desaparecen el límite de 12 meses hacia atrás y la validación "el primer vencimiento debe caer en uno de los días elegidos".
- [ ] Un patrón sin ninguna fecha da el error "entre esas fechas no hay vencimientos" asociado al campo "Termina el", y no se guarda (H16, H34).
- [ ] Se mantienen los límites: intervalo de 1 a 99 y cantidad de 1 a 1000 (H14).
- [ ] Formulario: "Comienza el: [fecha]" (hoy por defecto) y "Termina: Nunca / Hasta una fecha / Después de N veces". Con "Hasta una fecha" aparece "Termina el" (H15). No se preselecciona ningún día.
- [ ] El selector Ingreso / Gasto solo filtra las categorías y, si se cambia, borra la categoría elegida (H32).
- [ ] Cada error del patrón se muestra solo debajo de su campo. El preview destaca "Primer vencimiento: …" y debajo muestra los siguientes; si el patrón no es válido, dice en gris "Completá el patrón para ver las fechas" (H11, H34).
- [ ] Si la cuenta elegida tiene otra moneda que la anterior, se muestra el aviso de cambio de moneda (H3).
- [ ] La entrada del menú pasa de "Próximos" a "Recurrentes".
- [ ] Tests actualizados: calendario ("Comienza el" en cada frecuencia, conteo y "cada N"), validators (nombre de campo de los errores), crear (integración), schema Zod y service del frontend.

Spec: `../spec.md`.
