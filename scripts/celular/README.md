# Scripts del celular

Copia de los scripts que corren hoy en el celular servidor, para no perderlos si se rompe. Un cambio acá no llega solo al celular: hay que copiarlo, y al revés.

| Archivo | Dónde va en el celular |
|---|---|
| `iniciar.sh` | Debian: `/root/smartpocket-prueba/iniciar.sh` |
| `boot-smartpocket` | Termux: `~/.termux/boot/smartpocket` |
| `ssh-switch` | Termux: `~/.shortcuts/ssh-switch` |

Al copiarlos hay que reemplazar `DIRECCION_TAILSCALE` por la dirección del equipo, que no se escribe en el repo, y darles permiso de ejecución. Van con saltos de línea LF: con CRLF fallan.

Antes de tocar el celular, leer `docs/agents/servidor.md`.
