#!/bin/bash
# decompila_v6217.sh — Decompila tipos concretos del tML real (/tmp/tml/tModLoader.dll,
# que lleva el código de Terraria fusionado) a /tmp/dec/<Tipo>.cs para leerlos.
# Uso: bash decompila_v6217.sh Terraria.Mount Terraria.NPC ...
export DOTNET_ROOT=/tmp/sdk DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_ROLL_FORWARD=Major
mkdir -p /tmp/dec
for t in "$@"; do
  out="/tmp/dec/${t//./_}.cs"
  if [ -s "$out" ] && [ "$1" != "--forzar" ]; then
    echo "$t: ya está ($(wc -l < "$out") líneas)"; continue
  fi
  start=$(date +%s)
  /tmp/dotnethome/.dotnet/tools/ilspycmd /tmp/tml/tModLoader.dll -t "$t" > "$out" 2>/tmp/dec/err.log
  echo "$t: $(wc -l < "$out") líneas en $(( $(date +%s) - start )) s"
done
