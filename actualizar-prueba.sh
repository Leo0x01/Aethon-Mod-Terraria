#!/usr/bin/env bash
# ==================================================================
#  AethonModPrueba — ACTUALIZADOR DE FUENTES DE LA VERSIÓN DE PRUEBA
#  (Linux / macOS)
#
#  Gemelo de actualizar-fuente.sh, pero para LA VERSIÓN DE PRUEBA.
#
#  El repo trae DOS mods independientes, cada uno en su carpeta:
#    AethonMod        = la versión real      (su script es
#                        actualizar-fuente.sh)
#    AethonModPrueba  = la versión de prueba (su script es ESTE)
#  Este script solo lee la carpeta AethonModPrueba y solo escribe en
#  ModSources/AethonModPrueba: NUNCA toca ModSources/AethonMod ni el
#  AethonMod.tmod instalado.
#
#  Qué hace: git pull del repo + BORRADO de la versión anterior +
#  copia de la subcarpeta AethonModPrueba hacia
#  ModSources/AethonModPrueba, que es la carpeta que tModLoader compila
#  (Develop Mods > AethonModPrueba > Build & Reload).
# ==================================================================
set -euo pipefail
cd "$(dirname "$0")"

if command -v git >/dev/null 2>&1; then
    echo "[git] actualizando el repo..."
    git pull --ff-only
else
    echo "[aviso] git no está instalado: solo se copiará lo ya descargado."
fi

DEST=""
for BASE in \
    "$HOME/.local/share/Terraria/tModLoader" \
    "$HOME/Library/Application Support/Terraria/tModLoader"; do
    if [ -d "$BASE" ]; then DEST="$BASE/ModSources/AethonModPrueba"; break; fi
done
if [ -z "$DEST" ]; then
    echo "[ERROR] no encontré la carpeta de tModLoader. Ajusta BASE en este script"
    echo "        con tu ruta real (el juego te la dice: Mods > Develop Mods >"
    echo "        Open Mod Sources Folder)."
    exit 1
fi

echo "[borrando] la versión anterior..."
rm -rf "$DEST"

echo "[copiando] AethonModPrueba -> $DEST"
mkdir -p "$DEST"
if command -v rsync >/dev/null 2>&1; then
    rsync -a AethonModPrueba/ "$DEST/"
else
    cp -R AethonModPrueba/. "$DEST/"
fi

echo "[hecho] Fuente de la VERSIÓN DE PRUEBA actualizada en ModSources/AethonModPrueba"
echo "Ahora en el juego:  Mods -> Develop Mods -> AethonModPrueba -> Build + Reload"
echo "Comprueba en la lista de Mods que aparece «Aethon, el Grimorio Eterno — Prueba»"
echo "con el número de versión de la prueba (0.6.252, ...)."
