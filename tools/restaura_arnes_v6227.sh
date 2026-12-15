#!/usr/bin/env bash
# restaura_arnes_v6227.sh — v6.227 — vuelve a crear el arnés local
# (/home/z/my-project/arnes/AethonArnes) a partir de la copia del repositorio
# (tools/arnes_v6224/). Se usa cuando el sandbox se recicla y se pierde la
# carpeta de trabajo.
#
#   bash tools/restaura_arnes_v6227.sh
#
# No toca tools/arnes_v6224/ ni la carpeta de salida (los informes).
set -eu
REPO=$(cd "$(dirname "$0")/.." && pwd)
DESTINO=${1:-/home/z/my-project/arnes/AethonArnes}
mkdir -p "$(dirname "$DESTINO")"
rm -rf "$DESTINO"
mkdir -p "$DESTINO/Localization"
cp "$REPO"/tools/arnes_v6224/*.cs "$REPO"/tools/arnes_v6224/build.txt "$REPO"/tools/arnes_v6224/description.txt "$DESTINO/"
cp "$REPO"/tools/arnes_v6224/Localization/*.hjson "$DESTINO/Localization/"
echo "[arnés] restaurado en $DESTINO · $(ls "$DESTINO" | wc -l) entradas"
