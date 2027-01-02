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
- **Prueba de dos semanas**, del 31/12/2026 al 14/01/2027. Cambió al día siguiente: ver más abajo.

### 31/12/2026: el "hoy" sale de la fase

- **¿Por qué no se arregla acá el "hoy" en UTC?** Lo había anotado la IA como primera tarea. El usuario decidió que no es parte del despliegue, sea un arreglo chico o grande: está en la "Deuda conocida" del roadmap. Lo próximo a programar es el script de despliegue.

### 31/12/2026: cómo se aplican las migraciones

- **¿Por qué no `Migrate()` al arrancar?** En el trabajo del usuario se usa así, solo en producción. Lo malo: hay que evaluar antes si las migraciones van a aplicarse bien, para que no falle el arranque ya desplegado.
- **¿El bundle garantiza que funcione con la base de producción?** No, lo preguntó el usuario: trae las mismas migraciones. Sirve porque corre aparte de la API y se puede probar sobre una copia con los datos reales, sin sacarlos del celular.
- **¿Por qué migrar la copia y no la original?** En SQLite, EF reconstruye tablas enteras para muchos cambios, y parte del proceso no puede ir en una transacción. Si falla a la mitad, queda a medio migrar la copia.
- **Script SQL, descartado:** EF no genera scripts idempotentes para SQLite.
- El usuario aprobó el flujo, pidió que el backup se haga igual y no quiso empezar las pruebas ese día.

### 31/12/2026: despliegue automático, backups y pruebas

- **Las pruebas pasan a después del 3.9.** El usuario no quiere anotar en dos apps; con el historial importado usa solo SmartPocket y junta ideas para el 3.11.
- **Quiere despliegues automáticos y pensar más en grande, incluso con GitHub.** Rechazó un plan centrado en un script manual con versiones guardadas en el celular.
- **Tags y no cada push a `main`:** va liberando features y quiere que quede registrado.
- **`sshd` abierto:** la IA lo trató como un impedimento y el usuario lo corrigió: si hace falta, se abre y se resuelve cómo hacerlo seguro.
- **Cómo discutir con él:** ayudar a armar sus ideas y buscar cómo hacerlas posibles, no listar problemas. Mensajes cortos, un tema por vez, sin plan hasta que lo pida. También quiere aprender: explicar los conceptos nuevos en simple.

### 31/12/2026: quién despliega y cómo se entra

- **¿Por qué GitHub compila y el celular instala?** "PC o GitHub" mezclaba dos trabajos. Separados, el script `desplegar` es el mismo lo llame quien lo llame, y lo que se hace a mano al principio sirve para la versión automática. Reemplaza la propuesta de empezar con todo en la PC.
- **¿El celular tiene que escuchar a GitHub?** No: GitHub llama al celular (push). Se prefirió a que el celular consulte cada tanto (pull) porque es inmediato y el resultado se ve en GitHub. Reemplaza lo hablado el 30/12.
- **¿Quién lo corre en la PC?** El usuario, con un comando por SSH. La PC no compila ni guarda nada: es un control remoto.
- **¿Tailscale suma latencia?** Casi nada en casa, porque suele conectar directo por el wifi. Se comprueba con `tailscale ping`.
- **Todo desde la PC:** el usuario quiere tocar el celular lo menos posible. Por eso desaparece el switch, y el acceso completo de Claude también se habilita desde la PC.
- **¿Por qué una contraseña en la clave del usuario?** Claude corre en la misma PC: con la clave suelta podría habilitarse a sí mismo. El usuario lo aceptó.
- **Mini PC:** el usuario espera que el procedimiento sea el mismo, `desplegar v0.1.0`. Se ve cuando llegue.
- **¿Por qué `llm` y no `claude` en los nombres?** Lo pidió el usuario: la clave sirve para cualquier herramienta.
- **¿Por qué `desplegar` son dos scripts?** Detener e iniciar la app se hace desde Termux: lo que se inicia dentro de una sesión de Debian termina con ella. El backup y las migraciones necesitan Debian.
- **¿Por qué compara la lista de migraciones?** Para no instalar una versión más vieja que la base: el bundle viejo no conoce las migraciones nuevas y termina sin error.
- **Cómo se limita la clave de la IA:** en `authorized_keys`, con `restrict,command=`. `sshd` corre `acceso-llm` en lugar de lo pedido, y el script compara el pedido con una lista sin ejecutarlo. La instaló el usuario.
- **¿Por qué `sshd` usa un archivo de configuración propio?** Para no tocar el de Termux: se guarda en el repo y volver atrás es simple. Iniciar `sshd` a mano sin `-f ~/.ssh/sshd_smartpocket` usa el de Termux, que acepta contraseña y escucha en el wifi.

### 31/12/2026: backup diario

- **Google Drive** se prefirió a que la PC lo busque, al celular personal y a un repo privado: corre solo, no depende de otro equipo prendido y queda fuera de la casa.
- **Healthchecks.io, descartado por ahora:** el usuario no quiso sumar una herramienta solo por un aviso. Lo importante es poder ver el estado.
- **Acceso de Google:** proyecto y app `smartpocket-backup`, creados por el usuario. Para publicarla, Google pidió una página principal y una política de privacidad: se usan el repo y `docs/privacidad.md`, cuyo enlace apunta a `main` y funciona recién al unir la rama. Sin logo, porque exige verificación.
- **Tailscale no manda mensajes**, y Taildrop no se puede usar desde los scripts con la app de Android.

### 2/1/2027: QA y despliegue desde GitHub

- **¿Por qué QA?** El usuario pide cambios a Claude desde el celular y recibe una rama que no puede probar. La idea es suya: `smartpocket_qa/` en el mismo celular, sin backups y con una copia de la base de PROD.
- **El usuario elige qué va a QA**, con un botón de GitHub. Se descartó desplegar solas las ramas `claude/...`.
- **La copia de la base es una opción del botón**, pedida por el usuario: sin copiar, sigue con lo que cargó para probar.
- **PROD se instala sola al subir un tag**, sin otro OK. Un botón crea el tag cuando no hay PC a mano.
- **¿Por qué no cambian los scripts de PROD?** Buscan la app como `./SmartPocket.WebApi`, y QA se inicia con su ruta completa, así que no la ven.
- **¿Por qué el paquete llega por la entrada de `desplegar-qa`?** Una rama no tiene Release, y descargar un artefacto de GitHub exige un token en el celular.

## Qué falló y cómo se resolvió

- **El botón de SSH no apagaba.** `pgrep -x sshd` no encuentra el proceso cuando se inició con la ruta completa. Se usa `pgrep sshd`.
- **`Bad owner or permissions` en `~/.ssh/config`** (Windows): una cuenta borrada tenía permisos sobre la carpeta. `icacls /remove` no pudo quitarla; se hizo con PowerShell (`PurgeAccessRules`).
- **La app no volvía después del reinicio.** Termux:Boot estaba optimizada y Android retuvo la tarea hasta que se usó Termux. Se arregló con "No optimizar".
- **Una falsa alarma en esa misma prueba:** la app sí había arrancado, pero se probaba con el puerto 5080, el de la app mínima. El correcto es 8080. Ante un "no abre", confirmar primero la dirección y el puerto.
- **Un reinicio de la app por SSH tardó más de lo esperado** antes de arrancarla. No se encontró en qué paso; una vez iniciada respondió en segundos.
- **El bundle fallaba con `attempt to write a readonly database`.** La copia hecha con `VACUUM INTO` no conserva WAL. EF abre primero la base en solo lectura, y `SqliteConnectionInterceptor` intenta activar WAL en esa conexión. Se resuelve activando WAL en la copia antes de migrar. Es probable que le pase lo mismo a `dotnet ef database update` en un worktree nuevo, cuya base también se copia con `VACUUM INTO`; no se probó.

- **Conectar `rclone` con Drive costó varios intentos.** Para repetirlo: entrar con `ssh -L localhost:53682:localhost:53682 celular` y correr `rclone config reconnect drive:`.
  - `Ctrl+C` no copia el enlace: corta `rclone`. Se copia con clic derecho.
  - `address already in use`: se resolvió con `pkill -9 rclone`; lo probable es que hubiera quedado abierto un intento anterior.
  - `No code returned by remote server`: probablemente se abrió `http://127.0.0.1:53682/`, que es solo un aviso. El enlace correcto es el que sigue con `/auth?state=`.

- **La mudanza a PROD salió bien a la primera (2/1/2027).** La base se armó en la PC, se copió por SSH, se comparó la huella y se cargó con `restaurar`. La base de prueba quedó guardada en el celular como `-antes-de-restaurar`.
- **La hizo la IA, no el usuario.** La skill le dejaba los comandos a él; prefirió que los corra la IA, con su OK y el acceso habilitado.

## Preguntas que ya se respondieron

- **¿Hace falta el wake lock?** Sí: sin él, Android duerme el procesador.
- **¿Y si `ssh celular` no conecta?** Revisar que Tailscale esté conectado en la PC y que el celular se haya desbloqueado después del último reinicio. Si sigue igual, abrir Termux en el celular y correr `~/.termux/boot/smartpocket`.
- **¿Hay apps para administrar Termux?** Se vieron scrcpy, termux-services y Termux:API. Quedaron para más adelante.
- **¿Tailscale tiene que venir de F-Droid?** No. Solo Termux y sus complementos tienen que compartir origen.

## Fuera del repo

- **En la PC:** permisos para `ssh`, `scp` y `sftp` en `~/.claude/settings.json` y `~/.config/opencode/opencode.jsonc`; una clave SSH exclusiva para la IA y el atajo `celular` en `~/.ssh/`.
- **En el celular:** los scripts de `scripts/celular/`, con la dirección completa. Los restos de las primeras pruebas se borraron el 1/1/2027. `~/smartpocket-prueba.log` no es un resto: es el log de la app actual.
