#!/bin/bash
# build_v6189.sh — el constructor con paciencia (v6.189): el mismo método del
# build_v6184.sh (lanza el -build DESPEGADO y vigila SOLO el .tmod) + el
# entorno del sandbox reciclado (el SDK vive en /tmp/sdk y NO está en el PATH).
#   bash tools/build_v6189.sh
# Gate: "Compilation finished with 0 errors and 0 warnings" + el .tmod fresco.
set -u
export PATH=/tmp/sdk:$PATH
export DOTNET_ROOT=/tmp/sdk
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
MOD=$(cd "$(dirname "$0")/.." && pwd)/AethonMod   # v6.210: la ruta se resuelve desde ESTE script
TMOD=/home/z/.local/share/Terraria/tModLoader/Mods/AethonMod.tmod
LOG=/tmp/build_raw.log
# v6.209 — los errores de Roslyn NO salen por la consola: tML los escribe aquí
NATIVES=/tmp/tml/tModLoader-Logs/Natives.log
mkdir -p "$(dirname "$TMOD")"
cd /tmp/tml
ANTES=$(stat -c "%Y %s" "$TMOD" 2>/dev/null || echo "0 0")
rm -f "$LOG"; : > "$NATIVES" 2>/dev/null
setsid nohup bash start-tModLoader.sh -build "$MOD" > "$LOG" 2>&1 < /dev/null &
echo "[build] lanzado despegado · tmod antes: $ANTES"
for i in $(seq 1 90); do   # hasta ~7.5 min
  sleep 5
  AHORA=$(stat -c "%Y %s" "$TMOD" 2>/dev/null || echo "0 0")
  if [ "$AHORA" != "$ANTES" ] && [ "$AHORA" != "0 0" ]; then
    echo "[build] tmod NUEVO ($AHORA) — estabilizando…"
    sleep 20
    if grep -q -E "error CS|Build failed|failed with" "$LOG" "$NATIVES" 2>/dev/null; then
      echo "[build] ERRORES DE COMPILACIÓN:"; grep -h -E "error CS|Build failed" "$LOG" "$NATIVES" 2>/dev/null | sed -E 's#/home/z/my-project/mod/AethonMod/##' | sort -u | head -40
    fi
    pkill -9 -f "tModLoader.dll -build" 2>/dev/null
    pkill -9 -f "AethonMod.csproj" 2>/dev/null
    sleep 1
    grep -E "Compilation finished|warnings|Packaging|Building" "$LOG" | tail -4
    if ! grep -q "Compilation finished with 0 errors and 0 warnings" "$LOG"; then
      echo "[build] FALLÓ: la compilación no terminó 0 errores / 0 avisos"; exit 1
    fi
    echo "[build] LISTO: $(stat -c '%s B' "$TMOD") · md5 $(md5sum "$TMOD" | cut -d' ' -f1)"
    exit 0
  fi
  if grep -q -E "Build failed|failed with|error CS" "$LOG" "$NATIVES" 2>/dev/null; then
    echo "[build] FALLÓ:"; grep -h -E "error CS|Build failed|failed" "$LOG" "$NATIVES" 2>/dev/null | sed -E 's#/home/z/my-project/mod/AethonMod/##' | sort -u | head -40
    pkill -9 -f "tModLoader.dll -build" 2>/dev/null; exit 1
  fi
done
echo "[build] TIMEOUT: el tmod no cambió en ~7.5 min"; tail -15 "$LOG"; exit 1
