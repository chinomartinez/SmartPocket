#!/bin/bash
# Inicia la versión actual de SmartPocket: escucha dentro del celular y en Tailscale.
base=/root/smartpocket
export DOTNET_GCHeapHardLimit=40000000
export ConnectionStrings__SmartPocketContext="Data Source=$base/datos/smartpocket.db"
cd "$base/actual/app" && exec ./SmartPocket.WebApi --urls "http://127.0.0.1:8080;http://DIRECCION_TAILSCALE:8080"
