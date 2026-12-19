#!/usr/bin/env bash
# repite_bancos_v6236.sh — corre los bancos de la casa sobre el .tmod FINAL de
# la v6.236 (el que se entrega), uno detrás de otro. El resumen queda en
# arnes/salida/bancos_finales_v6236.txt (el banco del definitivo ya corrió
# delante, sobre este mismo binario).
set -u
REPO=/home/z/my-project/Aethon-Mod-Terraria
SALIDA=/home/z/my-project/arnes/salida
RESUMEN=$SALIDA/bancos_finales_v6236.txt
cd "$REPO" || exit 2
: > "$RESUMEN"
md5sum "$HOME/.local/share/Terraria/tModLoader/Mods/AethonMod.tmod" >> "$RESUMEN"
while read -r nombre modo segundos; do
  [ -z "$nombre" ] && continue
  bash tools/arnes_v6227.sh "$nombre" "$modo" "$segundos" > "/tmp/banco_${nombre}.log" 2>&1
  printf '%-12s ' "$nombre" >> "$RESUMEN"
  grep -m1 -o "RESUMEN: .*" "$SALIDA/${nombre}_informe.txt" >> "$RESUMEN" || echo "SIN RESUMEN" >> "$RESUMEN"
  grep -m1 "→ ARNÉS" "/tmp/banco_${nombre}.log" | sed 's/^ *//' >> "$RESUMEN"
  grep -m1 -o "excepciones ajenas a la sonda en el servidor: [0-9]*" "/tmp/banco_${nombre}.log" >> "$RESUMEN"
done <<'LISTA'
definitivo234 definitivo234 100
figuras233 figuras233 60
recuerdo222 recuerdo222 90
guardado guardado 60
vidadios vidadios 60
red red 60
vacio vacio 60
densidad densidad 240
LISTA
echo LISTO >> "$RESUMEN"
