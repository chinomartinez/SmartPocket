# Cómo funciona el servidor de SmartPocket

**La PC da la orden, GitHub fabrica la versión, y el celular la instala y la corre.** Este archivo explica cómo encajan las partes. Lo demás:

- [`estado.md`](estado.md): qué se decidió, qué se probó y qué falta.
- [`bitacora.md`](bitacora.md): el porqué de cada decisión y los problemas ya resueltos.
- [`servidor.md`](../../agents/servidor.md): qué puede hacer una IA en el servidor.
- [Skill `deploy`](../../../.claude/skills/deploy/SKILL.md): los pasos para sacar una versión, desplegar, diagnosticar y volver atrás.
- [`scripts/celular/`](../../../scripts/celular/README.md): los scripts y dónde va cada uno.

## Celular: el servidor

Son dos sistemas, uno dentro del otro:

- **Termux** es la base. Arranca todo, recibe las conexiones (`sshd`) y sube los backups (`rclone`).
- **Debian** corre dentro de Termux, con `proot-distro`, porque .NET no funciona directo en Android. Ahí están la app, la base y `sqlite3`.

```text
/root/smartpocket/            (en Debian)
├── actual -> versiones/v0.1.0    enlace a la versión en uso
├── versiones/v0.1.0/
│   ├── app/                  backend y webapp compilados, con su propio .NET
│   ├── migrar                bundle que aplica las migraciones
│   └── migraciones.txt       migraciones que espera esa versión
├── datos/smartpocket.db      la base
├── backups/                  los 3 últimos de antes de un despliegue, y los de antes de restaurar
├── entrada/                  donde se descarga el paquete
├── iniciar.sh                inicia la app
└── instalar.sh               pasos del despliegue
```

- **La app y los datos están separados.** Cambiar de versión es mover el enlace `actual`, sin tocar la base ni pisar la app que está andando. Queda guardada una sola versión; durante un despliegue hay dos.
- **Un solo proceso sirve todo:** la API en `/api` y la webapp como archivos ya compilados.
- **Al reiniciar el celular** hay que desbloquearlo una vez. Después, Termux espera a Tailscale e inicia `sshd`, el backup diario y la app.
- **Logs, en Termux:** `~/smartpocket-prueba.log` (la app), `~/desplegar.log`, `~/respaldar.log` y `~/acceso-llm.log`.

## GitHub: arma las versiones

- **En cada push** corre los tests de la webapp y del backend.
- **Con un tag** (`v0.1.0`), si los tests pasan, arma el paquete para el celular y lo publica en una Release.

## PC: desarrollo y órdenes

Se desarrolla, se sube el tag y se corre `desplegar`. El paquete no pasa por la PC: el celular lo descarga de GitHub.

Los scripts del celular están en el repo, pero un cambio no llega solo: hay que copiarlo.

Comandos, con `ssh celular` adelante:

| Comando | Para qué |
|---|---|
| `estado` | Ver si está todo bien |
| `desplegar v0.1.0` | Instalar una versión |
| `respaldar` | Hacer un backup ahora |
| `restaurar` | Cambiar la base por una copia, solo para emergencias |
| `habilitar-llm` | Dar acceso completo a la IA por una hora |

## Qué hace un despliegue

1. Descarga la versión y comprueba que llegó entera, con la app andando.
2. Detiene la app y hace un backup.
3. Migra una copia de la base, y revisa que esté sana y que los saldos no cambiaron.
4. Cambia la base y la versión, e inicia la app.
5. Si no responde, vuelve sola la versión anterior con su base.

## Backups

| | Diario | De despliegue |
|---|---|---|
| Dónde | Google Drive | El celular |
| Cuántos | 15 | 3 |
| Para qué | Se rompió o se perdió el celular | Una versión salió mal |

El diario corre una vez por día desde las 4. Si falla, reintenta a los 15 minutos; si el celular estaba apagado, lo hace al volver.

## Seguridad

- **Tailscale** es una red privada entre los equipos del usuario. La app y `sshd` solo escuchan ahí y dentro del celular: no se llega desde internet ni desde el wifi.
- **La app no tiene usuario ni contraseña.** Lo que la protege es Tailscale: quien entra a esa red ve los datos.
- **`sshd` acepta solo claves.** La del usuario puede todo; la de la IA, solo mirar, salvo que el usuario la habilite por una hora.
- **`rclone`** solo ve en Drive los archivos que él creó.

## Falta

Una guía para armar un servidor nuevo desde cero, quizás con el mini PC.
