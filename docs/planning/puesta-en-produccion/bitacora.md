# Bitácora de la fase 3.10

Historia de lo charlado: por qué se decidió cada cosa, qué falló y qué preguntó el usuario. Es para las sesiones de IA, así no hay que volver a explicarlo. El estado actual y los pendientes están en `estado.md`: si algo no coincide, vale `estado.md`.

**Cómo mantenerla:** al cerrar un tema, sumar la decisión o el hallazgo sin esperar a que el usuario lo pida. No se escriben direcciones IP, usuarios ni claves.

## Cómo trabajar esta fase con el usuario

- Prefiere charlar e ir iterando. No cuenta con leer estos docs: lo importante se le dice en la conversación.
- De a un paso, sin adelantarse. Primero se discute, después se planea.
- Sin spec: se decide sobre la marcha.
- Las pruebas en el celular las hace el usuario. La IA anota las horas, le da la dirección completa **con el puerto** y no cambia los tiempos de espera a mitad de la prueba.

## Decisiones, por fecha

### 27 y 28/12/2026: dónde alojarla

- **Punto de partida:** usar un celular viejo como servidor, sin rootearlo por ahora y sin otra PC disponible.
- **El orden cambió varias veces:** Oracle primero, después Cloudflare con el celular, y al final el celular con Tailscale.
- **Dividir la app** (webapp en un hosting, API en otro, base en Supabase o Turso) se descartó: suma piezas y obliga a cambiar la base, sin ventaja para un solo usuario.

### 29/12/2026: batería y reglas

- El usuario acepta enchufar el celular **una vez por día**. La batería es vieja y no está hinchada.
- La prueba de 12 horas salió bien. La estimación previa de la IA había sido demasiado pesimista.
- **Los niveles de seguridad se definieron antes de que la IA entrara al celular.** Motivo del usuario: que un modelo no esquive las instrucciones y termine ejecutando cosas ahí. Por eso también hay permisos en la PC, no solo texto. Usa Claude Code y opencode.
- El usuario pidió un **log de lo que hace la IA**. Está pendiente en `docs/agents/servidor.md`.

### 30/12/2026: cómo se entrega y cómo se entra

- **¿Por qué la API entrega la webapp y no Caddy?** Un solo proceso, y las dos partes siempre en la misma versión. La API responde solo bajo `/api`, así que pasar a Caddy no cambia ninguna URL.
- **¿Por qué se quitó `UsePathBase`?** Aceptaba las rutas con y sin `/api`, y `/accounts` chocaba con la pantalla de Cuentas. Con `MapGroup("/api")` el prefijo es obligatorio.
- **Tailscale en lugar de Cloudflare** para empezar: entra desde la computadora y el celular, sin dirección pública. Es probable que pueda instalarlo en la computadora del trabajo.
- **Despliegue automático:** el usuario lo imagina con GitHub Actions y SSH, y espera publicar más seguido después del MVP. Quedó como preferida la variante en la que el celular busca la versión nueva, porque permite dejar `sshd` apagado. Le preocupó la batería: por eso buscaría solo mientras carga o con un botón.
- **Plan B, mini PC:** el usuario prefiere un gasto único a pagar un hosting todos los meses. Eso descartó también a Oracle.
- **El PIN del celular no se quita**, aunque obligue a desbloquearlo después de un reinicio.
- **Prueba de dos semanas**, del 31/12/2026 al 14/01/2027.

### 31/12/2026: el "hoy" sale de la fase

- **¿Por qué no se arregla acá el "hoy" en UTC?** Lo había anotado la IA como primera tarea. El usuario decidió que no es parte del despliegue, sea un arreglo chico o grande: está en la "Deuda conocida" del roadmap. Lo próximo a programar es el script de despliegue.

## Qué falló y cómo se resolvió

- **El botón de SSH no apagaba.** `pgrep -x sshd` no encuentra el proceso cuando se inició con la ruta completa. Se usa `pgrep sshd`.
- **`Bad owner or permissions` en `~/.ssh/config`** (Windows): una cuenta borrada tenía permisos sobre la carpeta. `icacls /remove` no pudo quitarla; se hizo con PowerShell (`PurgeAccessRules`).
- **La app no volvía después del reinicio.** Termux:Boot estaba optimizada y Android retuvo la tarea hasta que se usó Termux. Se arregló con "No optimizar".
- **Una falsa alarma en esa misma prueba:** la app sí había arrancado, pero se probaba con el puerto 5080, el de la app mínima. El correcto es 8080. Ante un "no abre", confirmar primero la dirección y el puerto.
- **Un reinicio de la app por SSH tardó más de lo esperado** antes de arrancarla. No se encontró en qué paso; una vez iniciada respondió en segundos.

## Preguntas que ya se respondieron

- **¿Hace falta el wake lock?** Sí: sin él, Android duerme el procesador.
- **¿Se puede prender `sshd` desde la PC?** No: si está apagado, no hay por dónde entrar. Se prende con el botón del celular.
- **¿Cómo saber si SSH está prendido sin tocar el botón?** Con `ssh celular` desde la PC: si pide la contraseña, está prendido; si dice "Connection refused", está apagado.
- **¿Hay apps para administrar Termux?** Se vieron scrcpy, termux-services y Termux:API. Quedaron para más adelante.
- **¿Tailscale tiene que venir de F-Droid?** No. Solo Termux y sus complementos tienen que compartir origen.

## Fuera del repo

- **En la PC:** permisos para `ssh`, `scp` y `sftp` en `~/.claude/settings.json` y `~/.config/opencode/opencode.jsonc`; una clave SSH exclusiva para la IA y el atajo `celular` en `~/.ssh/`.
- **En el celular:** los scripts de `scripts/celular/`, con la dirección completa. También sobran, de las primeras pruebas, `/root/prueba` y `/opt/dotnet` en Debian, y `iniciar.sh.anterior` y `~/smartpocket-prueba.anterior.log`. La app no los necesita; borrarlos requiere el OK del usuario.
