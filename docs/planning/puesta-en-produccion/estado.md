# Puesta en producción (fase 3.10)

Qué se probó, qué se decidió y qué falta. Para entender cómo funciona, empezar por [`README.md`](README.md).

**Para retomar:** el despliegue automático ya está definido y sin programar (ver "Despliegue: cómo va a ser"). Los accesos por SSH ya están, salvo la clave de GitHub. El script `desplegar` funciona en el celular. GitHub publica una versión con cada tag. Por ahora el usuario corre `desplegar` a mano; que lo haga GitHub viene pronto, cuando él avise. El backup diario a Google Drive funciona y la restauración está probada. La limpieza está hecha. La fase está cerrada. La versión instalada se ve con `ssh celular estado`. Antes de conectarse al celular, leer `docs/agents/servidor.md`. El porqué de cada decisión y los problemas ya resueltos están en [`bitacora.md`](bitacora.md).

**Actualizado:** 2/1/2027

**Condición:** sin costo mientras alcance con el celular. Nada de servicios pagos ni de un dominio propio.

## Decisiones

- **Sin spec.** Se decide y se documenta sobre la marcha, en este archivo.
- **La API entrega la webapp.** Al publicar, la webapp compilada se copia dentro de la API: un solo proceso, y las dos siempre en la misma versión. A futuro puede reemplazarla un servidor web aparte, como Caddy, que entregue la webapp y le pase `/api` a la API.
- **Se empieza por Tailscale.** Solo entran los dispositivos del usuario, sin dirección pública. Primero se usa desde el celular personal; la computadora del trabajo se suma si deja instalarlo, que es lo más probable.
- **Si el celular no alcanza, se compra un mini PC.** Es un gasto único: frente a un hosting de 5 a 10 USD por mes, se paga solo con el tiempo. No se compra nada hasta terminar la prueba del celular.
- **Sin HTTPS.** Tailscale ya cifra el tráfico, aunque el navegador muestre `http://`.
- **La API no queda abierta en el wifi.** No tiene login, así que escucha solo en la dirección de Tailscale o dentro del propio servidor.
- **`sshd` siempre prendido**, solo por Tailscale y solo con claves (31/12/2026). El puerto no se abre nunca en el router. Ver "Accesos por SSH".

## Opciones, en orden

1. **Celular + Tailscale**, con su plan gratuito. Es lo que se está probando.
2. **Celular + Cloudflare.** Un Worker pide el login de Access en `workers.dev` y pasa los pedidos al celular por un túnel privado (Workers VPC). Sirve si hace falta entrar desde un equipo donde no se puede instalar Tailscale. Los datos pasan por Cloudflare.
3. **Mini PC usado + Tailscale.** Es el plan B. Se prefiere a una Raspberry porque suele venir con gabinete, fuente y SSD; la Raspberry conviene solo si se consigue barata. Con 8 GB de RAM y un SSD de 128 GB sobra. La mudanza es instalar Linux y Tailscale, copiar la base y publicar para `linux-x64`, o `linux-arm64` si es una Raspberry.

Con el servidor en casa, un corte de luz o de internet deja la app sin acceso desde afuera.

**Cuándo pasar al mini PC:** el celular se prueba dos semanas de uso real, después de la importación (fase 3.9): el usuario no va a anotar en dos apps a la vez, y lo que anote sirve para el pulido (3.11). Se cambia si se cae seguido, no vuelve bien después de un reinicio o calienta mucho.

Descartadas:

- **Oracle gratis:** puede recuperar las máquinas con poco uso, en 2026 recortó ese plan y los datos quedan fuera de casa.
- **Hosting pago:** es un gasto todos los meses.
- **Cloudflare Containers:** es pago y su disco es temporal.
- **Turso:** no se encontró soporte para EF Core.
- **Supabase con la API en Cloud Run o Render:** obliga a pasar a Postgres, y Supabase pausa el proyecto tras una semana sin uso.

## Hecho y comprobado

Equipo: Xiaomi Mi A2, Android 10, 4 GB de RAM, sin root. Debian corre dentro de Termux con `proot-distro`.

- **.NET 10 compila y corre** una app mínima, con `DOTNET_GCHeapHardLimit=40000000` (hexadecimal, 1 GB) para evitar un error conocido de memoria en Termux.
- **Batería y estabilidad (29/12/2026):** unas 12 horas desenchufado, con wake lock y una consulta cada 5 minutos. Sin cortes; la batería bajó de 97 a 87%.
- **Acceso por SSH** dentro de la red local, con un botón en el celular (Termux:Widget) que prende y apaga `sshd`. Se comprobó que apagado rechaza la conexión.
- **La API entrega la webapp (30/12/2026).** Probado en la PC, en Release y con una base vacía. La API responde solo bajo `/api`: antes también lo hacía sin el prefijo, y `/accounts` chocaba con la pantalla de Cuentas.
- **SmartPocket corre en el celular (30/12/2026).** Compilado en la PC para `linux-arm64`, con .NET incluido (126 MB) y una base vacía. Responde a los 7,4 segundos de iniciarlo, lee y escribe en SQLite, usa 113 MB de memoria y contesta en menos de 60 ms. Ese día se probó primero solo dentro del celular: el usuario la abrió en el navegador del celular y registró una transacción. Los detalles de diseño quedan para la fase 3.11.
- **Acceso por Tailscale (30/12/2026).** El usuario entró desde su celular personal, con datos móviles. Por la IP del wifi la app no responde.
- **Arranque después de un reinicio (30/12/2026).** Con Termux:Boot, SmartPocket vuelve sola unos 25 segundos después de desbloquear el celular, aunque se lo vuelva a bloquear. **Sin el primer desbloqueo no arranca**, tampoco Tailscale: si se reinicia y no hay nadie en casa, no hay acceso. No se le saca el PIN, porque quien agarre el celular tendría los datos y la red de Tailscale.
- **`sshd` permanente (31/12/2026).** Después de un reinicio, volvió junto con la app un segundo después de que apareció Tailscale. Por el wifi rechaza la conexión y no acepta contraseñas.
- **Reglas para la IA** en `docs/agents/servidor.md`, y permiso configurado para `ssh`, `scp` y `sftp` en Claude Code y opencode.

## Configuración del celular

- **Wake lock** (`termux-wake-lock`): necesario. Sin él, Android duerme el procesador y la app deja de responder.
- **Termux, Termux:Boot y Tailscale en "No optimizar"** en los ajustes de batería. Con Termux:Boot optimizada, Android retuvo el arranque casi 5 minutos, hasta que se usó Termux.
- **Origen de las apps:** Termux y sus complementos, todos de F-Droid, porque tienen que compartir la firma. Tailscale, de Google Play.
- **Tailscale:** "VPN siempre activa" en Android, sin "Bloquear conexiones sin VPN". En el panel, el vencimiento de la clave está desactivado solo para el servidor. Funnel no se activa.
- **Modo avión con el wifi prendido:** apaga la red móvil y ahorra batería.
- **Carga:** al ritmo medido alcanza una vez por día o menos. Un enchufe con temporizador evita que quede siempre al 100%. Si la batería se hincha o se calienta sin uso, se deja de usar.
- **IP fija en el router:** no hace falta. El atajo `celular` usa la dirección de Tailscale, que no cambia.

## Cómo corre hoy

Instalada con `desplegar`, con el historial real desde la mudanza del 2/1/2027 (fase 3.9). Hay una copia de los scripts del celular en `scripts/celular/`. La primera instalación, hecha a mano, se borró el 1/1/2027.

| Qué | Dónde |
|---|---|
| Versión en uso | Debian: `/root/smartpocket/actual`, un enlace a `versiones/<versión>` |
| Base | Debian: `/root/smartpocket/datos/smartpocket.db` |
| Backups de cada despliegue | Debian: `/root/smartpocket/backups/`, con la hora en UTC |
| Inicio de la app | Debian: `/root/smartpocket/iniciar.sh` |
| Arranque al encender | Termux: `~/.termux/boot/smartpocket` |
| Log de la app | Termux: `~/smartpocket-prueba.log` |
| Log de los despliegues | Termux: `~/desplegar.log` |
| Log del backup diario | Termux: `~/respaldar.log` |

- **Puerto:** 8080, en `127.0.0.1` y en la dirección de Tailscale. Se abre con `http://<dirección de Tailscale>:8080`.
- **`iniciar.sh`** define `DOTNET_GCHeapHardLimit` y la connection string con ruta absoluta, y corre `SmartPocket.WebApi` con `--urls`.
- **El script de arranque** activa el wake lock, espera a que exista la dirección de Tailscale, anota la hora en el log, inicia `sshd` y después la app, si no está corriendo. Sin esa espera, la app puede fallar al iniciar.
- **Si la app se cae, no se reinicia sola.** Es a propósito, para enterarse de los cortes durante la prueba.
- **Iniciar a mano, desde Termux:** `setsid nohup ~/.termux/boot/smartpocket > /dev/null 2>&1 < /dev/null &`
- **Detener, desde Termux:** `pkill -f SmartPocket.WebApi`

**Cómo se publica hoy:**

1. Subir el tag: `git tag v0.1.0` y `git push origin v0.1.0`. GitHub tarda unos 2 minutos y medio en publicar la Release.
2. Desde la PC, `ssh celular desplegar v0.1.0`. Tarda unos 45 segundos, y la app se corta unos 20.

Probado con `v0.0.5` (31/12/2026), un tag de prueba sobre la rama `deploy-3.10`.

## Falta probar

- [ ] Batería, temperatura y estabilidad con SmartPocket y Tailscale, dos semanas, cuando el usuario avise. El usuario anota si no abre, si calienta o si hubo que desbloquearlo; con SSH prendido se revisan errores, memoria y reinicios en el log
- [ ] Solo si hace falta Cloudflare: el túnel. Workers VPC está en beta, y no está confirmado que funcione sin dominio ni si Access pide una tarjeta
- [ ] Que Claude Code y opencode pidan permiso para `ssh`

## Cierre de la fase

Cerrada el 1/1/2027. Lo que se hizo para cerrarla:

- [x] Backup diario fuera del celular, y una prueba de restauración (1/1/2027). La primera corrida automática, la del 2/1/2027, salió bien y se subió a Drive
- [x] Limpiar el celular: la instalación de prueba, la app mínima y el SDK de .NET (1/1/2027)
- [x] Borrar el tag y la Release `v0.0.5` (1/1/2027)
- [x] Comando `restaurar`, para emergencias, probado en el celular (1/1/2027)
- [x] Skill `deploy`, con los pasos para sacar una versión, desplegarla, diagnosticar, volver atrás y restaurar (1/1/2027). Los permisos quedan en `docs/agents/servidor.md`
- [x] Resumen y explicación de todo para el usuario (1/1/2027). Quedó en [`README.md`](README.md)

Quedan para después: la prueba de dos semanas, que empieza cuando el usuario avise, con la 3.9 o sin ella, y que GitHub despliegue solo.

## Falta programar

En este orden:

1. [x] **Accesos por SSH.** La clave de GitHub se crea en el punto 4
2. [x] **Script `desplegar`** en el celular, con backup, migraciones y vuelta atrás. Se prueba a mano con la base de prueba y un paquete compilado en la PC, incluida una versión que falle a propósito
3. [x] **GitHub Actions arma la versión** al subir un tag: tests, compilación y Release, en `.github/workflows/version.yml`
4. [ ] **GitHub despliega solo** al terminar de compilar. Más adelante, después de usar un tiempo `desplegar` a mano
5. [x] **Backup diario** fuera del servidor, y una prueba de restauración
6. [x] **Build y tests en cada push**, en el mismo archivo que el punto 3

## Antes de cargar datos reales

- [x] Guardar la base con una ruta absoluta y permisos restringidos: solo la abre el usuario de la app

## Despliegue: cómo va a ser

Decidido el 31/12/2026, sin programar. Cada parte hace una sola cosa:

1. **El usuario sube un tag** (`v0.1.0`). Así libera por features y queda registrado qué salió.
2. **GitHub Actions arma la versión:** corre los tests, compila y guarda el paquete, con el bundle de migraciones, en una Release.
3. **El celular la instala** con un script propio, `desplegar v0.1.0`: descarga el paquete de GitHub y hace todos los pasos de abajo.

**Quién llama a `desplegar`:** primero el usuario, desde la PC, con algo como `ssh celular desplegar v0.1.0`. Cuando esté probado, GitHub: entra a Tailscale solo mientras dura el despliegue y corre el mismo comando por SSH. El resultado se ve en GitHub.

**Versiones guardadas:** en GitHub. En el celular queda la anterior solo hasta comprobar que la nueva responde.

**Descarga:** la hace `instalar.sh` desde la Release. El repo es público, así que el celular no necesita permisos. Un paquete copiado a mano en `/root/smartpocket/entrada/` tiene prioridad. Al desempaquetarlo se borra.

**Scripts** (31/12/2026):

- **`scripts/armar-version.sh v0.1.0`** arma el paquete en `artifacts/`: app, webapp, bundle, lista de migraciones y suma de control. Tarda unos 50 segundos y pesa 92 MB. Es el que va a usar GitHub Actions. El menú lateral de la webapp muestra ese número, que le llega en `VITE_APP_VERSION`; en desarrollo dice "desarrollo".
- **`desplegar`** corre en Termux: detiene e inicia la app y decide si hay que volver atrás. Si se corta la conexión, termina igual. Queda en `~/desplegar.log`.
- **`instalar.sh`** corre en Debian: paquete, backup, migración, revisiones y cambio de versión.
- **Simulados en la PC:** despliegue normal, migración que falla, versión que no responde, paquete dañado, saldos que cambian (con y sin `--saldos-cambian`), versión más vieja que la base, versión repetida y versión inválida. En todas las fallas la base quedó idéntica y volvió la versión anterior.
- **Probados en el celular (31/12/2026):** despliegue normal, en 29 segundos; migración que falla y versión que no arranca, que volvieron solas a la anterior con la base idéntica; conexión cortada a la mitad, que terminó igual; y un segundo despliegue a la vez, que se rechaza.
- **Una migración que cambia saldos a propósito** se confirma con `desplegar v0.1.0 --saldos-cambian`.

Se compila en Release fuera del celular (`linux-arm64`, con .NET incluido) y llega lista para correr. Cada versión va en su carpeta y un enlace `actual` apunta a la que se usa. La base y los backups van aparte, así que publicar no los pisa.

**Migraciones: con un bundle, sobre una copia de la base** (decidido el 31/12/2026, probado en la PC y en el celular). El bundle (`dotnet ef migrations bundle`) se compila fuera del celular para `linux-arm64`, porque el celular no tiene el SDK. La API no migra al arrancar. Orden:

1. Descarga de la versión nueva con la anterior andando. Los tests y la compilación ya pasaron en GitHub.
2. Detener la app.
3. Backup de la base. Se hace siempre, haya o no migraciones.
4. Hacer una copia de la base, activarle WAL (`PRAGMA journal_mode=WAL`) y correr el bundle sobre ella. Si termina con un código distinto de 0, falló.
5. Revisar la copia: `PRAGMA integrity_check`, `PRAGMA foreign_key_check`, y la cantidad de transacciones y el saldo de cada cuenta, iguales a los de antes. Si una migración los cambia a propósito, se confirma a mano.
6. Si algo falla, se descarta la copia y arranca la versión anterior con la base original, sin tocar.
7. Si sale bien, la copia migrada pasa a ser la base, se cambia `actual`, arranca la versión nueva y se comprueba que responda. Si no responde, vuelven la app y la base anteriores.

Este backup queda en el celular: no reemplaza al backup diario fuera del servidor.

**Bundle probado en la PC (31/12/2026)**, en Windows y con copias de la base de desarrollo:

- **Base al día:** no cambia nada y termina bien.
- **Base tres migraciones atrás:** las aplica. Mismas transacciones y mismos saldos por cuenta, y pasan los dos `PRAGMA` de revisión.
- **Migración que falla:** termina con código 1 y la copia queda a medio migrar, con la primera aplicada. Los saldos y los `PRAGMA` dan bien igual, así que **las revisiones no reemplazan mirar el código de salida**.

Se genera desde `backend/src/` con `dotnet ef migrations bundle --project SmartPocket.Persistence --self-contained -r linux-arm64 --configuration Release -o <salida>`, y pesa 115 MB. Se corre con `--connection`, pero necesita igual `ConnectionStrings__SmartPocketContext` definida, porque la factory la exige.

**Y en el Debian del celular (31/12/2026)**, con `DOTNET_GCHeapHardLimit=40000000` y sin detener la app: crea una base desde cero con las 10 migraciones en 8 segundos, y la segunda corrida no cambia nada. Copiarlo por SSH tardó 9 segundos. En Debian falta `sqlite3`, que `desplegar` necesita para el backup, el WAL y las revisiones.

## QA y despliegue desde GitHub

Decidido el 2/1/2027, en curso. QA sirve para probar una rama desde el celular antes de unirla.

- **Un solo QA**, en `/root/smartpocket_qa`, puerto 8081, por Tailscale. Sin backups y con datos reales, copiados de PROD.
- **Después de un reinicio queda apagado**, hasta el próximo despliegue.
- **No está aislado de PROD:** corre en el mismo Debian y con el mismo usuario.
- **Nombre de la versión:** `qa-<commit>`, que se ve en el menú lateral.
- **Si falla la preparación o una migración,** vuelve a iniciar la versión que estaba. Si la nueva no responde, queda así.
- **Los logs de GitHub son públicos:** ahí no pueden salir datos ni direcciones.

En este orden:

1. [x] `desplegar-qa` e `instalar-qa.sh`. Simulados en la PC el 2/1/2027, en WSL, con la app real y una base inventada: con copia y sin copia, paquete cortado, migración que falla, rama sin las migraciones de la base, versión que no arranca, saldos que cambian, y PROD y QA andando a la vez sin afectarse. En el celular, ese mismo día: 31 segundos desde la PC con copia de PROD, 105 MB de memoria, y PROD siguió con el mismo proceso. Sin copiar y las fallas solo se probaron en la PC
2. [ ] Workflow con un botón, en `.github/workflows/qa.yml`: elige la rama y si copia la base de PROD. Escrito el 2/1/2027; falta la configuración de abajo, unirlo a `main`, que es cuando aparece el botón, y probarlo
3. [ ] PROD se instala sola al subir un tag, solo si el commit está en `main`, con otra clave limitada a `desplegar`. Un botón crea el tag

**Configuración del botón de QA.** La hace el usuario, una sola vez:

- **Celular:** `acceso-qa` en Termux y la clave pública de GitHub en `authorized_keys`, con `restrict,command=` como la de la IA.
- **Tailscale, reglas de acceso:** la etiqueta `tag:github-qa` llega solo al puerto 8022 del celular. La regla general no puede quedar abierta para todos (`"src": ["*"]`): GitHub llegaría a PROD, que no tiene login. Pasa a `autogroup:member`, y un `tests` con `deny` al 8080 lo comprueba al guardar.
- **Tailscale, Trust credentials:** OpenID Connect con GitHub, sujeto `repo:chinomartinez/SmartPocket:environment:qa`, permiso `auth_keys` de escritura y esa etiqueta. Así no se guarda una clave de Tailscale en GitHub.
- **GitHub, entorno `qa`**, con los secretos `TAILSCALE_ID`, `CELULAR_DIRECCION`, `CELULAR_USUARIO`, `CELULAR_HUELLA` (la clave pública del `sshd` del celular: `ssh-ed25519 ...`) y `CELULAR_CLAVE`.

## Accesos por SSH

Decidido el 31/12/2026, en curso. El objetivo del usuario es tocar el celular lo menos posible.

- [x] Tailscale en la PC. Llega al celular directo por el wifi, en 6 ms
- [x] Clave del usuario con contraseña, y el atajo `celular` por Tailscale
- [x] Clave de la IA limitada con `~/acceso-llm` (copia en `scripts/celular/`): `estado`, `recursos` y `log`. Cada pedido queda en `~/acceso-llm.log`. Probado: rechaza otros comandos, la terminal y `sftp`
- [x] `sshd` solo por Tailscale y sin contraseña de Termux, prendido desde el arranque, con `~/.ssh/sshd_smartpocket`
- [x] Botón `ssh-switch` quitado del celular
- [x] `habilitar-llm`, probado en el celular: da acceso, y `cortar` detiene lo que esté corriendo y vuelve al límite
- [ ] Clave de GitHub, cuando despliegue solo

Cómo tiene que quedar:

- **Solo por Tailscale**, tampoco desde el wifi. La PC suma Tailscale y el atajo `celular` pasa a usar esa dirección, que no cambia.
- **Solo con claves**, sin contraseña de Termux. Son tres:
  - **Usuario:** acceso completo. La clave lleva una contraseña que se escribe en cada uso. No se guarda en `ssh-agent`: Claude corre en la misma PC y podría usarla.
  - **IA** (Claude Code, opencode u otra): limitada a ver estado, recursos y logs, y a `desplegar`. El límite lo pone el celular.
  - **GitHub:** solo `desplegar`.
- **Acceso completo de la IA por 1 hora:** lo habilita el usuario desde la PC, con algo como `ssh celular habilitar-llm`. `habilitar-llm` guarda la hora de vencimiento y `acceso-llm` la revisa en cada pedido; al vencer, corta lo que esté corriendo. `habilitar-llm cortar` lo quita antes. Durante esa hora el límite son las reglas, no una barrera.
- **`sshd` arranca con el celular**, junto con la app, y el botón `ssh-switch` desaparece.
- **El celular se toca solo para** desbloquearlo después de un reinicio, enchufarlo, o arreglarlo si se cae Tailscale o `sshd`.

Hasta que exista `desplegar`, publicar necesita el OK del usuario cada vez. Las claves las configura siempre él.

## Backup

- **Decidido:** uno por día alcanza; el usuario anota una o dos veces al día. Además, uno antes de cada despliegue.
- **Van a Google Drive, sin cifrar**, con las últimas 15 copias (eran 30; lo cambió el usuario el 1/1/2027). Los sube `rclone` desde Termux, con el permiso `drive.file`: solo ve los archivos que él creó. Necesita un acceso propio de Google, porque el que trae `rclone` se está retirando, y hay que publicarlo: en modo prueba vence a la semana.
- **`respaldar`** hace el backup y conserva 15 copias. Con `--diario` lo inicia el arranque: corre una vez por día desde las 4, y si falla reintenta a los 15 minutos.
- **`ssh celular estado`** muestra la app, el último backup, el último despliegue, el espacio y el acceso de la IA. Marca `ATENCIÓN` si el último backup tiene más de un día y medio.
- **Restauración probada el 1/1/2027** con la base de prueba: se bajó la copia de Drive a una carpeta aparte, pasó la revisión de SQLite, tenía las mismas filas por tabla que la original y la app funcionó con ella en otro puerto.
- **Los de cada despliegue:** se guardan los 3 últimos (decidido por el usuario el 31/12/2026).
- Propuesta de la IA: tener la copia afuera antes de dejar la app actual, porque desde ese día los gastos están solo en el celular.

## Números de versión

Decidido el 1/1/2027: `v0.1.1` si son solo arreglos, `v0.2.0` si hay algo nuevo, y `v1.0.0` el día que el usuario deje la app actual y use solo SmartPocket.

## Volver atrás

Decidido el 1/1/2027: **los errores se arreglan hacia adelante**, con una versión nueva. Lo demás es para emergencias.

| Caso | Qué se hace |
|---|---|
| La versión falla al instalarse | `desplegar` vuelve solo a la anterior |
| Bug encontrado después, sin migraciones nuevas | Versión nueva con el arreglo. Si urge, `desplegar` con la versión anterior |
| Bug encontrado después, con migraciones nuevas | Versión nueva con el arreglo. `desplegar` rechaza la anterior, porque no conoce la base |
| Datos dañados | `restaurar`: se pierde lo cargado después de la copia |

- **`restaurar`** sin parámetros muestra las copias del celular y de Drive. `restaurar <copia>` cambia la base y mantiene la versión; `restaurar <copia> v0.1.0` cambia las dos. Pide escribir `RESTAURAR`.
- Antes guarda la base actual en `backups/`, aunque esté dañada. Esas copias no se borran solas.
- Usa el mismo recorrido que `desplegar`: migra y revisa la copia antes de cambiarla, y si la app no responde vuelve a la base anterior.
- **Simulado en la PC**, 12 casos: desde Drive y desde el celular, con otra versión, copia dañada, base actual dañada o ausente, versión que no corresponde, app que no responde, y que `desplegar` siga igual.
- **Probado en el celular el 1/1/2027** con la base de prueba: se creó una cuenta, se restauró la copia de Drive y la cuenta desapareció; con la base guardada antes, volvió. Tarda unos 30 segundos. Cambiar también la versión solo se simuló: hoy no hay otra publicada.

## Ideas para más adelante

- **Panel del servidor**, quizás con el mini PC, con los datos de `estado`. Un `/health` en la API le serviría de base.
- **Avisos** si falla el backup: por WhatsApp, un bot o una tarea programada de una IA. No por mail, que el usuario no mira.

## Herramientas para más adelante

Si el servidor es el celular. Hoy alcanza con SSH.

- **termux-services:** iniciar, detener y guardar los logs de SmartPocket.
- **Termux:API:** leer la batería y la temperatura desde un comando. No necesita permisos de cámara, ubicación ni contactos.
- **scrcpy:** ver y manejar el celular desde la PC. Usa la depuración por USB, que da acceso a todo el teléfono: solo por cable, y apagada al terminar. Antes hay que sumar `adb` a los permisos de Claude Code y opencode.
