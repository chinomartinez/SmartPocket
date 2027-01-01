#!/bin/bash
# Pasos de un despliegue dentro de Debian. Lo llama desplegar, que detiene e inicia la app.
#   preparar <version> [--restaurar]     descarga y desempaqueta la versión, con la app andando
#   migrar <version> [--restaurar] [--saldos-cambian]
#                                        backup, migración sobre una copia y cambio de versión
#   confirmar                            borra la versión anterior
#   volver                               vuelve a la versión y a la base anteriores
#   copiar                               escribe una copia de la base en la salida, con la app andando
#   version                              muestra la versión actual
#   listar                               muestra los backups guardados en el celular
#   recibir [backup]                     deja lista una copia para restaurar: un backup o la entrada
# migrar y volver necesitan la app detenida. Con --restaurar usan la copia recibida, no la base actual.
set -euo pipefail
umask 077
export DOTNET_GCHeapHardLimit=40000000

base=${SMARTPOCKET_BASE:-/root/smartpocket}
descargas=${SMARTPOCKET_DESCARGAS:-https://github.com/chinomartinez/SmartPocket/releases/download}
backups_a_guardar=3
db=$base/datos/smartpocket.db
nueva=$base/datos/nueva.db
anterior=$base/datos/anterior.db
recibida=$base/datos/recibida.db

fallar() { echo "ERROR: $*" >&2; exit 1; }

# SQLite puede dejar cambios en -wal: los tres archivos van siempre juntos.
borrar_base() { rm -f "$1" "$1-wal" "$1-shm"; }
mover_base() {
  borrar_base "$2"
  local sufijo
  for sufijo in -wal -shm ""; do
    if [[ -e $1$sufijo ]]; then mv "$1$sufijo" "$2$sufijo"; fi
  done
}

apuntar_actual() {
  ln -sfn "versiones/$1" "$base/actual.nuevo"
  mv -T "$base/actual.nuevo" "$base/actual"
}

version_actual() { if [[ -L $base/actual ]]; then basename "$(readlink "$base/actual")"; fi; }

# Un resumen, para comparar sin mostrar los datos.
resumen() {
  sqlite3 -bail "$1" "SELECT COUNT(*) FROM Transactions;
    SELECT a.Id, a.InitialBalance, COUNT(t.Id), printf('%.2f', TOTAL(t.SignedAmount))
    FROM Accounts a LEFT JOIN Transactions t ON t.AccountId = a.Id AND NOT t.IsDeleted
    GROUP BY a.Id ORDER BY a.Id;" | sha256sum
}

validar_version() { [[ ${1:-} =~ ^v[0-9]+\.[0-9]+\.[0-9]+$ ]] || fallar "versión inválida: se espera algo como v0.1.0"; }

preparar() {
  validar_version "${1:-}"
  local version=$1 paquete=smartpocket-$1.tar.gz destino=$base/versiones/$1
  [[ -f $db || ${2:-} == --restaurar ]] || fallar "no está la base en $db"
  [[ ! -e $anterior ]] || fallar "quedó un despliegue a medias: revisar y correr 'instalar.sh confirmar' o 'instalar.sh volver'"
  if [[ $(version_actual) == "$version" ]]; then
    [[ ${2:-} == --restaurar ]] || fallar "$version ya es la versión actual"
    return 0
  fi
  mkdir -p "$base/entrada"
  # Un paquete copiado a mano en entrada/ tiene prioridad sobre el de GitHub.
  if [[ ! -f $base/entrada/$paquete ]]; then
    echo "Descargando $version"
    curl -fsSL --retry 3 -o "$base/entrada/$paquete.sha256" "$descargas/$version/$paquete.sha256" \
      && curl -fsSL --retry 3 -o "$base/entrada/$paquete.parcial" "$descargas/$version/$paquete" \
      || fallar "no se pudo descargar $version"
    mv "$base/entrada/$paquete.parcial" "$base/entrada/$paquete"
  fi
  (cd "$base/entrada" && sha256sum --quiet -c "$paquete.sha256") \
    || { rm -f "$base/entrada/$paquete"*; fallar "el paquete está dañado o incompleto"; }

  rm -rf "$destino"
  mkdir -p "$destino"
  tar -xzf "$base/entrada/$paquete" -C "$destino"
  [[ -f $destino/app/SmartPocket.WebApi && -f $destino/migrar && -s $destino/migraciones.txt ]] || fallar "al paquete le faltan archivos"
  chmod +x "$destino/app/SmartPocket.WebApi" "$destino/migrar"
  rm -f "$base/entrada/$paquete"*
  echo "$version preparada"
}

# El backup de cada despliegue. Deja una copia en $nueva, para migrarla.
hacer_backup() {
  local version=$1 backup
  mkdir -p "$base/backups"
  backup=$base/backups/$(date -u +%Y%m%d-%H%M%SZ)-antes-de-$version.db
  sqlite3 -bail "$db" "VACUUM INTO '$backup'" || fallar "no se pudo hacer el backup"
  [[ $(sqlite3 "$backup" "PRAGMA integrity_check") == ok ]] || fallar "el backup no pasa la revisión"
  echo "Backup hecho: $(basename "$backup")"
  # Conserva el nuevo y los anteriores más recientes: el nombre empieza con la fecha.
  # El nuevo se excluye a propósito, para no borrarlo si el reloj se atrasó.
  find "$base/backups" -maxdepth 1 -name '*-antes-de-v*.db' ! -name "$(basename "$backup")" \
    | sort | head -n "-$((backups_a_guardar - 1))" | xargs -r rm -f

  cp "$backup" "$nueva"
}

# Antes de restaurar. Si la base está dañada no frena: guarda los archivos como están.
# Estas copias no entran en la limpieza de los backups de despliegue.
guardar_actual() {
  local copia sufijo
  copia=$base/backups/$(date -u +%Y%m%d-%H%M%SZ)-antes-de-restaurar
  mkdir -p "$base/backups"
  if [[ ! -f $db ]]; then
    echo "No había una base para guardar"
  elif sqlite3 -bail "$db" "VACUUM INTO '$copia.db'" && [[ $(sqlite3 "$copia.db" "PRAGMA integrity_check") == ok ]]; then
    echo "Base actual guardada: $(basename "$copia.db")"
  else
    rm -f "$copia.db"
    for sufijo in "" -wal -shm; do
      if [[ -e $db$sufijo ]]; then cp "$db$sufijo" "$copia-rota.db$sufijo" || fallar "no se pudo guardar la base actual"; fi
    done
    echo "AVISO: la base actual está dañada; se guardó como está: $(basename "$copia-rota.db")"
  fi
}

migrar() {
  validar_version "${1:-}"
  local version=$1 destino=$base/versiones/$1 antes opcion restaurar= saldos_cambian=
  for opcion in "${@:2}"; do
    case "$opcion" in
      --restaurar) restaurar=1 ;;
      --saldos-cambian) saldos_cambian=1 ;;
      *) fallar "opción desconocida: $opcion" ;;
    esac
  done
  [[ -d $destino ]] || fallar "$version no está preparada"
  [[ ! -e $anterior ]] || fallar "quedó un despliegue a medias"

  borrar_base "$nueva"
  if [[ -n $restaurar ]]; then
    [[ -f $recibida ]] || fallar "no hay una copia para restaurar"
    guardar_actual
    mv "$recibida" "$nueva"
  else
    hacer_backup "$version"
  fi
  # VACUUM INTO no conserva WAL, y sin WAL el bundle falla al abrir la base.
  sqlite3 "$nueva" "PRAGMA journal_mode=WAL" > /dev/null
  antes=$(resumen "$nueva")

  # La factory de EF exige la variable, aunque la base se pasa con --connection.
  export ConnectionStrings__SmartPocketContext="Data Source=$nueva;Pooling=False"
  "$destino/migrar" --connection "$ConnectionStrings__SmartPocketContext" > "$destino/migrar.log" 2>&1 \
    || { tail -n 5 "$destino/migrar.log" >&2; fallar "falló una migración"; }

  # También detecta una base con migraciones que esta versión no conoce.
  sqlite3 "$nueva" "SELECT MigrationId FROM __EFMigrationsHistory ORDER BY 1" | tr -d '\r' \
    | cmp -s - <(tr -d '\r' < "$destino/migraciones.txt") || fallar "las migraciones de la base no son las de $version"
  [[ $(sqlite3 "$nueva" "PRAGMA integrity_check") == ok ]] || fallar "la copia migrada no pasa integrity_check"
  [[ -z $(sqlite3 "$nueva" "PRAGMA foreign_key_check") ]] || fallar "la copia migrada tiene referencias rotas"
  if [[ -z $saldos_cambian && $(resumen "$nueva") != "$antes" ]]; then
    fallar "cambiaron las transacciones o los saldos; si es a propósito, usar --saldos-cambian"
  fi
  echo "Migraciones bien"

  version_actual > "$base/version-anterior"
  mover_base "$db" "$anterior"
  mover_base "$nueva" "$db"
  apuntar_actual "$version"
  echo "Versión cambiada a $version"
}

confirmar() {
  local actual carpeta
  actual=$(version_actual)
  [[ -n $actual ]] || fallar "no hay una versión actual"
  for carpeta in "$base"/versiones/*/; do
    if [[ $(basename "$carpeta") != "$actual" ]]; then rm -rf "$carpeta"; fi
  done
  rm -f "$base/version-anterior"
  borrar_base "$anterior"
  echo "$actual confirmada"
}

volver() {
  local version
  [[ -f $anterior && -f $base/version-anterior ]] || fallar "no hay una versión anterior"
  version=$(cat "$base/version-anterior")
  mover_base "$anterior" "$db"
  if [[ -n $version ]]; then apuntar_actual "$version"; else rm -f "$base/actual"; fi
  rm -f "$base/version-anterior"
  echo "Se volvió a ${version:-ninguna versión}"
}

copiar() {
  local carpeta
  carpeta=$(mktemp -d)
  # shellcheck disable=SC2064
  trap "rm -rf '$carpeta'" EXIT
  # Sin -readonly, sqlite3 crearía una base vacía si falta la original.
  [[ -f $db ]] || fallar "no está la base en $db"
  sqlite3 -readonly -bail "$db" "VACUUM INTO '$carpeta/copia.db'" || fallar "no se pudo copiar la base"
  [[ $(sqlite3 "$carpeta/copia.db" "PRAGMA integrity_check") == ok ]] || fallar "la copia no pasa la revisión"
  [[ $(sqlite3 "$carpeta/copia.db" "SELECT COUNT(*) > 0 FROM __EFMigrationsHistory") == 1 ]] || fallar "la copia no es una base de SmartPocket"
  cat "$carpeta/copia.db"
}

version() { version_actual; }

listar() { find "$base/backups" -maxdepth 1 -name '*.db' -printf '%f\n' | sort; }

recibir() {
  local nombre=${1:-}
  borrar_base "$recibida"
  mkdir -p "$base/datos"
  if [[ -n $nombre ]]; then
    [[ $nombre != */* && $nombre == *.db && -f $base/backups/$nombre ]] || fallar "no existe la copia $nombre"
    cp "$base/backups/$nombre" "$recibida"
  else
    cat > "$recibida"
  fi
  if [[ $(sqlite3 -readonly "$recibida" "PRAGMA integrity_check" 2>&1) != ok ]] \
    || [[ $(sqlite3 -readonly "$recibida" "SELECT COUNT(*) > 0 FROM __EFMigrationsHistory" 2>&1) != 1 ]]; then
    borrar_base "$recibida"
    fallar "la copia está dañada o no es una base de SmartPocket"
  fi
  echo "Copia lista"
}

accion=${1:-}
shift || true
case "$accion" in
  preparar | migrar | confirmar | volver | copiar | version | listar | recibir) "$accion" "$@" ;;
  *) fallar "uso: instalar.sh preparar|migrar|confirmar|volver|copiar|version|listar|recibir" ;;
esac
