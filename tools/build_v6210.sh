#!/bin/bash
# build_v6210.sh — EL BUILD CON FRENO (v6.210).
#   bash tools/build_v6210.sh
#
# El mismo freno de la v6.209 en TRES pasos (la SForja volvió a la v6.188:
# el freno de ASSETS de la v6.209 viajaba con las armas nuevas y MUERIÓ con
# ellas — su cubría de sprites ya no existe):
#   1) LA AUDITORÍA DE TEXTURAS (tools/audita_texturas_v6209.py): cada
#      textura que tML carga solo existe (ModItem, ModProjectile, ModNPC,
#      ModBuff, ModDust, ModTile, cabezas de jefe, resaltados) y cada asset
#      pedido a mano (texturas, sonidos, música, shaders) también.
#   2) LA COMPILACIÓN       (tools/build_v6189.sh): «Compilation finished with
#      0 errors and 0 warnings».
#   3) EL ARTEFACTO         (auditoría en modo --tmod): todo lo anterior
#      contra lo que VIAJA en el .tmod, y ninguna imagen del .tmod pasa del
#      tope de lado.
set -u
REPO=$(cd "$(dirname "$0")/.." && pwd)
TMOD=${TMOD:-$HOME/.local/share/Terraria/tModLoader/Mods/AethonMod.tmod}
cd "$REPO" || exit 1

echo "=== 1/3 LA AUDITORÍA DE TEXTURAS (contra el fuente) ==="
python3 tools/audita_texturas_v6209.py || { echo "[build] FRENA: faltan texturas que tML carga solo"; exit 1; }

echo "=== 2/3 LA COMPILACIÓN ==="
bash tools/build_v6189.sh || { echo "[build] FRENA: la compilación falló"; exit 1; }

echo "=== 3/3 EL ARTEFACTO (contra el .tmod que acaba de nacer) ==="
python3 tools/audita_texturas_v6209.py --tmod "$TMOD" || { echo "[build] FRENA: el .tmod está mal"; exit 1; }
echo "[build] v$(sed -n 's/^version[[:space:]]*=[[:space:]]*//p' AethonMod/build.txt) VERIFICADO: $(stat -c '%s B' "$TMOD") · md5 $(md5sum "$TMOD" | cut -d' ' -f1)"
