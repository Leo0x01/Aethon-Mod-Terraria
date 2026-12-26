#!/usr/bin/env bash
# build_prueba.sh — compila LA VERSIÓN DE PRUEBA (la carpeta AethonModPrueba) tal
# cual es, sin tocar nada.
#
# La carpeta AethonModPrueba es un mod independiente de AethonMod: este guion
# no copia archivos de una carpeta a otra ni cambia ningún fuente. Lee SOLO
# AethonModPrueba/ y escribe el resultado en una carpeta de datos aparte
# (xdg-prueba), así que el AethonMod.tmod de la versión real no se pisa.
#
# Es para el entorno de trabajo de Linux, que tiene su propio tModLoader
# (W/tml) y su SDK (W/sdk). En el juego se compila igual que cualquier mod:
# Mods > Develop Mods > AethonModPrueba > Build + Reload.
#
#   bash tools/build_prueba.sh
set -u
W=/home/z/my-project/.work_aethon
FUENTE=$W/Aethon-Mod-Terraria/AethonModPrueba
XDG=$W/xdg-prueba
export XDG_DATA_HOME=$XDG
export DOTNET_ROOT=$W/sdk
export PATH=$W/sdk:$PATH
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
RUNTIME=$W/xdg-run
mkdir -p "$RUNTIME" && chmod 700 "$RUNTIME"
export XDG_RUNTIME_DIR=$RUNTIME

TMOD=$XDG/Terraria/tModLoader/Mods/AethonModPrueba.tmod
LOG=$W/build_prueba.log
NATIVES=$W/tml/tModLoader-Logs/Natives.log

[ -f "$FUENTE/build.txt" ] || { echo "[prueba] no encuentro $FUENTE"; exit 2; }
echo "[prueba] compilando $FUENTE (versión $(sed -n 's/^version = //p' "$FUENTE/build.txt"))…"
mkdir -p "$(dirname "$TMOD")"
rm -f "$TMOD"; rm -f "$LOG"; : > "$NATIVES" 2>/dev/null
cd "$W/tml" || exit 2
setsid nohup bash start-tModLoader.sh -build "$FUENTE" > "$LOG" 2>&1 < /dev/null &
for i in $(seq 1 240); do
  sleep 5
  if grep -q -E "Build failed|failed with|error CS" "$LOG" "$NATIVES" 2>/dev/null; then
    echo "[prueba] FALLÓ:"
    grep -h -E "error CS|Build failed|failed" "$LOG" "$NATIVES" 2>/dev/null | sed -E 's#^.*/AethonModPrueba/##' | sort -u | head -20
    pkill -9 -f "tModLoader.dll -build" 2>/dev/null
    exit 1
  fi
  if [ -f "$TMOD" ] && grep -q "Compilation finished" "$LOG" 2>/dev/null; then
    sleep 5   # que el empaquetado termine de escribir antes de medir el archivo
    grep -E "Compilation finished|Packaging" "$LOG" | tail -n 2
    echo "[prueba] LISTO: $(stat -c%s "$TMOD") bytes"
    md5sum "$TMOD" | cut -d' ' -f1
    exit 0
  fi
done
echo "[prueba] se acabó el tiempo sin compilación"
exit 2
