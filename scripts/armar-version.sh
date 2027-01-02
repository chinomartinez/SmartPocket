#!/usr/bin/env bash
# Arma el paquete de una versión para el celular: app, webapp y bundle de migraciones.
# Uso: scripts/armar-version.sh v0.1.0 [carpeta de salida]
# Para QA va el commit en lugar del número: qa-3f2a1bc. desplegar no lo acepta, así que no llega a PROD.
set -euo pipefail

version=${1:-}
[[ $version =~ ^(v[0-9]+\.[0-9]+\.[0-9]+|qa-[0-9a-f]{7,40})$ ]] \
  || { echo "Uso: $0 v0.1.0|qa-3f2a1bc [carpeta de salida]" >&2; exit 1; }
raiz=$(cd "$(dirname "$0")/.." && pwd)
salida=${2:-$raiz/artifacts}
mkdir -p "$salida"
salida=$(cd "$salida" && pwd)
trabajo=$(mktemp -d)
trap 'rm -rf "$trabajo"' EXIT

# La factory de EF exige una connection string, pero armar el bundle no abre ninguna base.
export ConnectionStrings__SmartPocketContext="Data Source=no-usar.db"

# La webapp muestra este número en el menú lateral.
export VITE_APP_VERSION="$version"
(cd "$raiz/webapp" && pnpm run build) > "$trabajo/webapp.log" 2>&1 &
webapp=$!

cd "$raiz/backend/src"
dotnet publish SmartPocket.WebApi/SmartPocket.WebApi.csproj -c Release -r linux-arm64 --self-contained -o "$trabajo/paquete/app"
dotnet ef migrations bundle --project SmartPocket.Persistence --self-contained -r linux-arm64 \
  --configuration Release -o "$trabajo/paquete/migrar"

wait "$webapp" || { cat "$trabajo/webapp.log" >&2; exit 1; }
cp -r "$raiz/webapp/dist" "$trabajo/paquete/app/wwwroot"

# Lista de migraciones que la base tiene que tener al terminar.
for archivo in SmartPocket.Persistence/Migrations/[0-9]*_*.cs; do
  nombre=$(basename "$archivo" .cs)
  [[ $nombre == *.Designer ]] || echo "$nombre"
done | sort > "$trabajo/paquete/migraciones.txt"

cd "$trabajo"
tar -czf "smartpocket-$version.tar.gz" -C paquete app migrar migraciones.txt
sha256sum "smartpocket-$version.tar.gz" > "smartpocket-$version.tar.gz.sha256"
mv "smartpocket-$version.tar.gz" "smartpocket-$version.tar.gz.sha256" "$salida/"
echo "Listo: $salida/smartpocket-$version.tar.gz"
