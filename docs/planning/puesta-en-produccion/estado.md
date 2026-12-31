# Puesta en producción (fase 3.10)

Qué se probó, qué se decidió y qué falta.

**Para retomar:** la prueba de dos semanas del celular está en curso (31/12/2026 al 14/01/2027). Mientras tanto se programa lo de "Falta programar", en ese orden. Antes de conectarse al celular, leer `docs/agents/servidor.md`. El porqué de cada decisión y los problemas ya resueltos están en [`bitacora.md`](bitacora.md).

**Actualizado:** 30/12/2026

**Condición:** sin costo mientras alcance con el celular. Nada de servicios pagos ni de un dominio propio.

## Decisiones

- **Sin spec.** Se decide y se documenta sobre la marcha, en este archivo.
- **La API entrega la webapp.** Al publicar, la webapp compilada se copia dentro de la API: un solo proceso, y las dos siempre en la misma versión. A futuro puede reemplazarla un servidor web aparte, como Caddy, que entregue la webapp y le pase `/api` a la API.
- **Se empieza por Tailscale.** Solo entran los dispositivos del usuario, sin dirección pública. Primero se usa desde el celular personal; la computadora del trabajo se suma si deja instalarlo, que es lo más probable.
- **Si el celular no alcanza, se compra un mini PC.** Es un gasto único: frente a un hosting de 5 a 10 USD por mes, se paga solo con el tiempo. No se compra nada hasta terminar la prueba del celular.
- **La API no queda abierta en el wifi.** No tiene login, así que escucha solo en la dirección de Tailscale o dentro del propio servidor.
- **`sshd` apagado por defecto.** Dejarlo siempre abierto exige antes tres cosas: entrar solo con claves, una clave de despliegue que solo pueda publicar y una clave de la IA sin acceso completo. El puerto no se abre nunca en el router.

## Opciones, en orden

1. **Celular + Tailscale**, con su plan gratuito. Es lo que se está probando.
2. **Celular + Cloudflare.** Un Worker pide el login de Access en `workers.dev` y pasa los pedidos al celular por un túnel privado (Workers VPC). Sirve si hace falta entrar desde un equipo donde no se puede instalar Tailscale. Los datos pasan por Cloudflare.
3. **Mini PC usado + Tailscale.** Es el plan B. Se prefiere a una Raspberry porque suele venir con gabinete, fuente y SSD; la Raspberry conviene solo si se consigue barata. Con 8 GB de RAM y un SSD de 128 GB sobra. La mudanza es instalar Linux y Tailscale, copiar la base y publicar para `linux-x64`, o `linux-arm64` si es una Raspberry.

Con el servidor en casa, un corte de luz o de internet deja la app sin acceso desde afuera.

**Cuándo pasar al mini PC:** el celular se prueba dos semanas con datos de prueba, del 31/12/2026 al 14/01/2027. Se cambia si se cae seguido, no vuelve bien después de un reinicio o calienta mucho.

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
- **Reglas para la IA** en `docs/agents/servidor.md`, y permiso configurado para `ssh`, `scp` y `sftp` en Claude Code y opencode.

## Configuración del celular

- **Wake lock** (`termux-wake-lock`): necesario. Sin él, Android duerme el procesador y la app deja de responder.
- **Termux, Termux:Boot y Tailscale en "No optimizar"** en los ajustes de batería. Con Termux:Boot optimizada, Android retuvo el arranque casi 5 minutos, hasta que se usó Termux.
- **Origen de las apps:** Termux y sus complementos, todos de F-Droid, porque tienen que compartir la firma. Tailscale, de Google Play.
- **Tailscale:** "VPN siempre activa" en Android, sin "Bloquear conexiones sin VPN". En el panel, el vencimiento de la clave está desactivado solo para el servidor. Funnel no se activa.
- **Modo avión con el wifi prendido:** apaga la red móvil y ahorra batería.
- **Carga:** al ritmo medido alcanza una vez por día o menos. Un enchufe con temporizador evita que quede siempre al 100%. Si la batería se hincha o se calienta sin uso, se deja de usar.
- **IP fija en el router:** opcional. Si la IP cambia, hay que actualizar el atajo `celular` en la PC.

## Cómo corre hoy

Es la instalación de prueba, hecha a mano. La reemplaza el script de despliegue. Hay una copia de los scripts del celular en `scripts/celular/`.

| Qué | Dónde |
|---|---|
| App publicada | Debian: `/root/smartpocket-prueba/app` |
| Base de prueba | Debian: `/root/smartpocket-prueba/datos/smartpocket.db` |
| Inicio de la app | Debian: `/root/smartpocket-prueba/iniciar.sh` |
| Arranque al encender | Termux: `~/.termux/boot/smartpocket` |
| Log | Termux: `~/smartpocket-prueba.log` |

- **Puerto:** 8080, en `127.0.0.1` y en la dirección de Tailscale. Se abre con `http://<dirección de Tailscale>:8080`.
- **`iniciar.sh`** define `DOTNET_GCHeapHardLimit` y la connection string con ruta absoluta, y corre `SmartPocket.WebApi` con `--urls`.
- **El script de arranque** activa el wake lock, espera a que exista la dirección de Tailscale, anota la hora en el log e inicia la app si no está corriendo. Sin esa espera, la app puede fallar al iniciar. No prende `sshd`.
- **Si la app se cae, no se reinicia sola.** Es a propósito, para enterarse de los cortes durante la prueba.
- **Iniciar a mano, desde Termux:** `setsid nohup ~/.termux/boot/smartpocket > /dev/null 2>&1 < /dev/null &`
- **Detener, desde Termux:** `pkill -f SmartPocket.WebApi`

**Cómo se publicó, desde la PC:**

1. `pnpm run build` en `webapp/`.
2. En `backend/src/`: `dotnet publish SmartPocket.WebApi/SmartPocket.WebApi.csproj -c Release -r linux-arm64 --self-contained -o <salida>`.
3. Copiar `webapp/dist` a `<salida>/wwwroot`.
4. Crear la base vacía con `dotnet ef database update --project SmartPocket.Persistence`, pasando su ruta en `ConnectionStrings__SmartPocketContext`. Sin esa variable, migra la base local de desarrollo.
5. Pasar todo en un `tar` por SSH a `/root/smartpocket-prueba`, dentro de Debian, y dar permiso de ejecución a `iniciar.sh` y a `SmartPocket.WebApi`.

## Falta probar

- [ ] HTTPS: con la app de Tailscale para Android el tráfico va cifrado, pero el navegador muestra `http://`. Para tener HTTPS hay que correr Tailscale dentro de Termux
- [ ] Batería, temperatura y estabilidad con SmartPocket y Tailscale, dos semanas (31/12/2026 al 14/01/2027). El usuario anota si no abre, si calienta o si hubo que desbloquearlo; con SSH prendido se revisan errores, memoria y reinicios en el log
- [ ] Solo si hace falta Cloudflare: el túnel. Workers VPC está en beta, y no está confirmado que funcione sin dominio ni si Access pide una tarjeta
- [ ] Que `sshd` se apague solo al cumplirse la hora
- [ ] Cambiar el botón `ssh-switch` por dos, `ssh-prender` y `ssh-apagar`, que avisen si ya está así. Con uno solo no se sabe el estado sin tocarlo, y tocarlo lo cambia. Antes de copiarlos se le muestran al usuario; después, actualizar `AGENTS.md`
- [ ] Que Claude Code y opencode pidan permiso para `ssh`

## Falta programar

En este orden:

1. [ ] **El mismo "hoy" en toda la app.** Desde las 21, lo que usa `DateTime.UtcNow` ya toma la fecha de mañana. Hay que usar `UserClock` (`SmartPocket.Features/Shared/Clock/`), que ya usan recurrentes y la evolución de Reportes. Queda por cambiar:
   - Dashboard: `AccountBalancesQueryHandler` y `MonthlyBalancesQueryHandler`
   - Validators de crear y editar: transacciones, transferencias, compras y suscripciones de tarjeta
   - Validator del pago de resúmenes: `CreditCardStatementPaymentsBulkCommandValidator`
   - Dominio: `Transaction`, `CreditCardPurchase` y `CreditCardSubscription`. No conocen `UserClock`: hay que decidir cómo reciben la fecha
   - Las marcas de auditoría (`CreatedAt`, `LastModifiedAt`) quedan en UTC
2. [ ] **Script de despliegue**, con backup, migraciones y vuelta atrás. Ver "Despliegue: idea actual"
3. [ ] **Backup diario** fuera del servidor, y una prueba de restauración
4. [ ] **Build y tests en cada push**

## Antes de cargar datos reales

- [ ] Lo pendiente de `docs/agents/servidor.md`: clave SSH limitada, log de comandos y SSH sin contraseña
- [ ] Decidir dónde se guarda el backup
- [ ] Guardar la base con una ruta absoluta y permisos restringidos

## Despliegue: idea actual

Se compila en Release fuera del celular (`linux-arm64`, con .NET incluido) y se copia lista para correr. Cada versión va en su carpeta y un enlace `actual` apunta a la que se usa. La base y los backups van aparte, así que publicar no los pisa.

Orden: tests y compilación, copia, detener la app, backup, migraciones, cambiar `actual`, arrancar y comprobar. Si falla, vuelve a la versión anterior; si hubo migraciones, también se restaura el backup.

1. **A mano**, con la base vacía.
2. **Para el MVP:** un script que se corre desde la PC, con SSH prendido.
3. **Después del MVP, automático, con el mismo script.** Publica solo las versiones marcadas con un tag. Dos formas posibles:
   - **El celular busca la versión nueva** que armó GitHub Actions, por ejemplo mientras carga, más un botón "Actualizar". Permite dejar `sshd` apagado. Es la preferida por ahora.
   - **GitHub Actions entra por SSH**, a través de Tailscale. Necesita `sshd` siempre abierto y una clave que solo pueda publicar.

## Herramientas para más adelante

Si el servidor es el celular. Hoy alcanza con SSH y el botón.

- **termux-services:** iniciar, detener y guardar los logs de SmartPocket. No para `sshd`, que queda apagado por defecto.
- **Termux:API:** leer la batería y la temperatura desde un comando, y mostrar el resultado del botón de SSH sin abrir una ventana. No necesita permisos de cámara, ubicación ni contactos.
- **scrcpy:** ver y manejar el celular desde la PC. Usa la depuración por USB, que da acceso a todo el teléfono: solo por cable, y apagada al terminar. Antes hay que sumar `adb` a los permisos de Claude Code y opencode.
