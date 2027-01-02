# Scripts del celular

Copia de los scripts que corren hoy en el celular servidor, para no perderlos si se rompe. Un cambio acá no llega solo al celular: hay que copiarlo, y al revés.

| Archivo | Dónde va en el celular |
|---|---|
| `iniciar.sh` | Debian: `/root/smartpocket/iniciar.sh` |
| `instalar.sh` | Debian: `/root/smartpocket/instalar.sh`. Pasos del despliegue que corren en Debian |
| `desplegar` | Termux: `$PREFIX/bin/desplegar`. Instala una versión y vuelve atrás si falla |
| `boot-smartpocket` | Termux: `~/.termux/boot/smartpocket` |
| `sshd_smartpocket` | Termux: `~/.ssh/sshd_smartpocket`. Configuración de `sshd` |
| `acceso-llm` | Termux: `~/acceso-llm`. Límite de la clave de la IA |
| `respaldar` | Termux: `$PREFIX/bin/respaldar`. Backup diario a Google Drive |
| `restaurar` | Termux: `$PREFIX/bin/restaurar`. Cambia la base por una copia, solo para emergencias |
| `estado` | Termux: `$PREFIX/bin/estado`. Resumen del servidor |
| `habilitar-llm` | Termux: `$PREFIX/bin/habilitar-llm`. Lo corre el usuario |
| `desplegar-qa` | Termux: `$PREFIX/bin/desplegar-qa`. Instala una rama en QA |
| `acceso-qa` | Termux: `~/acceso-qa`. Límite de la clave de GitHub: solo `desplegar-qa`. **Todavía no está en el celular** |
| `instalar-qa.sh` | Debian: `/root/smartpocket_qa/instalar-qa.sh`. Pasos de QA que corren en Debian |

Al copiarlos hay que reemplazar `DIRECCION_TAILSCALE` por la dirección del equipo, que no se escribe en el repo, y darles permiso de ejecución. Van con saltos de línea LF: con CRLF fallan.

Antes de tocar el celular, leer `docs/agents/servidor.md`.
