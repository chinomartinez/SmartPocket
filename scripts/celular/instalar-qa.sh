#!/bin/bash
# Pasos de QA dentro de Debian. Lo llama desplegar-qa, que detiene e inicia la app.
#   recibir             desempaqueta el paquete que llega por la entrada, con QA andando
#   migrar [--copiar]   prepara la base y cambia la versión; con --copiar, parte de la base de PROD
#   iniciar             inicia QA: escucha dentro del celular y en Tailscale
# No hace backups: la base de QA se puede perder. La de PROD solo se lee, para copiarla.
set -euo pipefail
umask 077
export DOTNET_GCHeapHardLimit=40000000

base=${SMARTPOCKET_QA_BASE:-/root/smartpocket_qa}
prod=${SMARTPOCKET_BASE:-/root/smartpocket}
db=$base/datos/smartpocket.db
nueva=$base/datos/nueva.db

fallar() { echo "ERROR: $*" >&2; exit 1; }

# Este script borra carpetas: no sigue si no apunta a la de QA.
[[ $base == /*/smartpocket_qa ]] || fallar "la carpeta de QA tiene que llamarse smartpocket_qa"

# SQLite puede dejar cambios en -wal: los tres archivos van siempre juntos.
borrar_base() { rm -f "$1" "$1-wal" "$1-shm"; }

# El mismo resumen que compara instalar.sh, para avisar acá lo que frenaría en PROD.
resumen() {
  sqlite3 -bail "$1" "SELECT COUNT(*) FROM Transactions;
    SELECT a.Id, a.InitialBalance, COUNT(t.Id), printf('%.2f', TOTAL(t.SignedAmount))
    FROM Accounts a LEFT JOIN Transactions t ON t.AccountId = a.Id AND NOT t.IsDeleted
    GROUP BY a.Id ORDER BY a.Id;" | sha256sum
}

recibir() {
  rm -rf "${base:?}/nueva"
  mkdir -p "$base/nueva" "$base/datos"
  tar -xzf - -C "$base/nueva" || fallar "el paquete está dañado o incompleto"
  [[ -f $base/nueva/app/SmartPocket.WebApi && -f $base/nueva/migrar && -s $base/nueva/migraciones.txt ]] \
    || fallar "al paquete le faltan archivos"
  chmod +x "$base/nueva/app/SmartPocket.WebApi" "$base/nueva/migrar"
  echo "Paquete recibido"
}

migrar() {
  local antes sufijo origen consejo
  [[ -d $base/nueva ]] || fallar "no hay un paquete recibido"
  borrar_base "$nueva"
  if [[ ${1:-} == --copiar || ! -f $db ]]; then
    origen="PROD" consejo="actualizar la rama con main"
    "$prod/instalar.sh" copiar > "$nueva" || fallar "no se pudo copiar la base de PROD"
  else
    origen="QA" consejo="repetir copiando la base de PROD"
    sqlite3 -bail "$db" "VACUUM INTO '$nueva'" || fallar "no se pudo leer la base de QA"
  fi
  echo "Se parte de la base de $origen"

  # La copia no conserva WAL, y sin WAL el bundle falla al abrir la base.
  sqlite3 "$nueva" "PRAGMA journal_mode=WAL" > /dev/null
  antes=$(resumen "$nueva")

  # La factory de EF exige la variable, aunque la base se pasa con --connection.
  export ConnectionStrings__SmartPocketContext="Data Source=$nueva;Pooling=False"
  "$base/nueva/migrar" --connection "$ConnectionStrings__SmartPocketContext" > "$base/migrar.log" 2>&1 \
    || fallar "falló una migración; el detalle está en $base/migrar.log"

  # El bundle no avisa si la base tiene migraciones que la rama no conoce.
  sqlite3 "$nueva" "SELECT MigrationId FROM __EFMigrationsHistory ORDER BY 1" \
    | cmp -s - <(tr -d '\r' < "$base/nueva/migraciones.txt") \
    || fallar "la base de $origen tiene migraciones que la rama no conoce: $consejo"
  [[ $(sqlite3 "$nueva" "PRAGMA integrity_check") == ok ]] || fallar "la base migrada no pasa integrity_check"
  [[ -z $(sqlite3 "$nueva" "PRAGMA foreign_key_check") ]] || fallar "la base migrada tiene referencias rotas"
  [[ $(resumen "$nueva") == "$antes" ]] \
    || echo "AVISO: las migraciones cambian transacciones o saldos; en PROD, desplegar frenaría"
  echo "Migraciones bien"

  borrar_base "$db"
  for sufijo in -wal -shm ""; do
    if [[ -e $nueva$sufijo ]]; then mv "$nueva$sufijo" "$db$sufijo"; fi
  done
  rm -rf "${base:?}/actual"
  mv "$base/nueva" "$base/actual"
}

# Va con la ruta completa a propósito: los scripts de PROD buscan la app como ./SmartPocket.WebApi,
# y así no confunden QA con PROD.
iniciar() {
  export ConnectionStrings__SmartPocketContext="Data Source=$db"
  cd "$base/actual/app"
  exec "$base/actual/app/SmartPocket.WebApi" --urls "http://127.0.0.1:8081;http://DIRECCION_TAILSCALE:8081"
}

accion=${1:-}
shift || true
case "$accion" in
  recibir | migrar | iniciar) "$accion" "$@" ;;
  *) fallar "uso: instalar-qa.sh recibir|migrar|iniciar" ;;
esac
