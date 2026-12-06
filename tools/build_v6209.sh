#!/bin/bash
# build_v6209.sh — EL BUILD CON FRENO (v6.209).
#   bash tools/build_v6209.sh
#
# El porqué: la v6.207 compiló «0 errores · 0 avisos» y aun así NO CARGÓ en
# el cliente del usuario. El build de tModLoader no mira ni una sola imagen:
# empaqueta los PNG tal cual. Así que aquí hay dos frenos ANTES de compilar
# y una comprobación DESPUÉS, sobre el .tmod de verdad:
#   1) EL FRENO DE ASSETS   (tools/assets_v6209.py verificar): ningún PNG pasa
#      de 8192 px por lado · las hojas de cada tira cuadran con su manifiesto
#      · los Frames del .cs son los del manifiesto · los 12 sprites de item.
#   2) LA AUDITORÍA DE TEXTURAS (tools/audita_texturas_v6209.py): cada
#      textura que tML carga solo existe (ModItem, ModProjectile, ModNPC,
#      ModBuff, ModDust, ModTile, cabezas de jefe, resaltados) y cada asset
#      pedido a mano (texturas, sonidos, música, shaders) también.
#   3) LA COMPILACIÓN       (tools/build_v6189.sh): «Compilation finished with
#      0 errors and 0 warnings».
#   4) EL ARTEFACTO         (auditoría en modo --tmod): todo lo anterior
#      contra lo que VIAJA en el .tmod, y ninguna imagen del .tmod pasa del
#      tope de lado.
set -u
REPO=$(cd "$(dirname "$0")/.." && pwd)
TMOD=${TMOD:-$HOME/.local/share/Terraria/tModLoader/Mods/AethonMod.tmod}
cd "$REPO" || exit 1

echo "=== 1/4 EL FRENO DE ASSETS ==="
python3 tools/assets_v6209.py verificar || { echo "[build] FRENA: hay assets que el cliente no va a poder cargar"; exit 1; }

echo "=== 2/4 LA AUDITORÍA DE TEXTURAS (contra el fuente) ==="
python3 tools/audita_texturas_v6209.py || { echo "[build] FRENA: faltan texturas que tML carga solo"; exit 1; }

echo "=== 3/4 LA COMPILACIÓN ==="
bash tools/build_v6189.sh || { echo "[build] FRENA: la compilación falló"; exit 1; }

echo "=== 4/4 EL ARTEFACTO (contra el .tmod que acaba de nacer) ==="
python3 tools/audita_texturas_v6209.py --tmod "$TMOD" || { echo "[build] FRENA: el .tmod está mal"; exit 1; }
echo "[build] v$(sed -n 's/^version[[:space:]]*=[[:space:]]*//p' AethonMod/build.txt) VERIFICADO: $(stat -c '%s B' "$TMOD") · md5 $(md5sum "$TMOD" | cut -d' ' -f1)"
