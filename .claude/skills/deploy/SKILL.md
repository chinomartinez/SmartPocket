---
name: deploy
description: Despliegue y operación del servidor de SmartPocket. Úsala al sacar una versión (tag y Release), desplegarla, diagnosticar por qué la app no anda en el servidor, volver a una versión anterior o restaurar un backup.
---

# Despliegue de SmartPocket

El usuario sube un tag, GitHub corre los tests y publica la Release, y el servidor la instala con `desplegar`, que hace un backup, migra una copia de la base y vuelve solo a la versión anterior si algo falla.

Antes de conectarte, leé `docs/agents/servidor.md`: define qué es libre, qué necesita el OK del usuario y qué hace solo él. Los porqués están en `docs/planning/puesta-en-produccion/`.

## Conectarse

El usuario usa `ssh celular <comando>`, con su clave. La IA usa la suya; la dirección sale del atajo, porque no se escribe en el repo:

```bash
servidor() {
  local campo; campo() { ssh -G celular | awk -v c="$1" '$1 == c { print $2 }'; }
  ssh -F /dev/null -o BatchMode=yes -o ConnectTimeout=8 -o IdentitiesOnly=yes \
    -i ~/.ssh/smartpocket_celular -p "$(campo port)" "$(campo user)@$(campo hostname)" "$@"
}
servidor estado
```

Siempre acepta `estado`, `recursos` y `log`. Para lo demás, el usuario habilita una hora con `ssh celular habilitar-llm`.

## Sacar una versión

1. **Elegí el commit.** Va sobre `main`, subido y con los tests de GitHub en verde para ese mismo commit. No hay `gh` en la PC; el repo es público y alcanza con la API: `https://api.github.com/repos/chinomartinez/SmartPocket/actions/runs?head_sha=<sha completo>`.
2. **Leé cada migración nueva** desde el tag anterior, en `backend/src/SmartPocket.Persistence/Migrations`. Listo cuando podés decir de cada una si toca transacciones, saldos iniciales o cuentas, y qué cambia.
3. **Proponé el número:**
   - `v0.1.1`: solo arreglos.
   - `v0.2.0`: hay algo nuevo.
   - `v1.0.0`: el día que el usuario deje su app actual y use solo SmartPocket.
4. **Pedí el OK** con el número, qué trae y qué hacen las migraciones. Después, `git tag <versión> <sha>` y `git push origin <versión>`.
5. **Esperá la Release.** Listo cuando `https://api.github.com/repos/chinomartinez/SmartPocket/releases/tags/<versión>` responde 200 y trae el `.tar.gz` y el `.sha256`. Una versión publicada no se reemplaza: si salió mal, se saca otra con el número siguiente.

## Desplegar

Pasale al usuario `ssh celular desplegar <versión>`. Si te habilitó y te dio el OK, corrélo vos.

- `LISTO`: la versión quedó andando. Confirmalo con `estado`, sin líneas `ATENCIÓN`.
- `FALLÓ`: quedó andando la anterior, con su base. Buscá la causa en la salida.
- `GRAVE`: la app puede estar detenida. Avisá enseguida y seguí por "Diagnosticar".

**Saldos.** `desplegar` compara las transacciones y los saldos antes y después de migrar, y frena si cambiaron. `--saldos-cambian` saltea esa comparación. Usala solo cuando el cambio es a propósito, lo explicaste con la migración en la mano y el usuario lo confirmó. Si frena sin que lo esperaras, es un bug de la migración: buscá la causa.

## Diagnosticar

1. `estado`: las líneas `ATENCIÓN` dicen qué mirar.
2. `recursos` y `log`. El log puede tener datos reales: avisá antes de leerlo.
3. Contá qué encontraste y qué proponés, y esperá el OK para tocar algo.

Si no conecta: Tailscale apagado en la PC, o el celular se reinició y falta desbloquearlo una vez.

## Volver atrás

Los errores se arreglan **hacia adelante**, con una versión nueva. Lo demás, solo si urge:

| Caso | Salida de emergencia |
|---|---|
| La versión con el bug no trajo migraciones | `desplegar` con la versión anterior |
| Trajo migraciones | `desplegar` rechaza la anterior. Queda `restaurar` con el backup `antes-de-<versión con el bug>` y la versión anterior |
| Datos dañados | `restaurar` con una copia |

## Restaurar

Se pierde de vista lo cargado después de la copia. Con datos reales lo corre el usuario; vos lo guiás:

1. `ssh celular restaurar` muestra las copias del celular y de Google Drive.
2. Elijan la más nueva anterior al problema, y decile desde qué fecha y hora se pierde. Las del celular llevan la hora en UTC.
3. `ssh celular restaurar <copia>` mantiene la versión de la app; `restaurar <copia> <versión>` cambia las dos. Pide escribir `RESTAURAR`.
4. Termina como `desplegar`: `LISTO`, `FALLÓ` o `GRAVE`. La base reemplazada queda en el celular como `<fecha>-antes-de-restaurar.db`, para poder deshacerlo.

## Si cambia el procedimiento

Los scripts viven en `scripts/celular/` y el celular tiene una copia: un cambio se prueba, se copia según `scripts/celular/README.md` y se refleja acá.
