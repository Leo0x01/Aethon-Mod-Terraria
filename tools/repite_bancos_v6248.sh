#!/usr/bin/env bash
# repite_bancos_v6248.sh — corre los QUINCE bancos de la casa sobre el .tmod
# FINAL de la v6.248 (el que se entrega), uno detrás de otro. El resumen queda
# en arnes/salida/bancos_finales_v6248.txt.
#
# Los catorce de la v6.247 más el nuevo de esta versión: burla248 (la burla
# del grimorio ante la muerte: una de cada diez muertes, por la voz, nunca
# por chat, con la cuenta de cada jugador por separado).
set -u
REPO=/home/z/my-project/Aethon-Mod-Terraria
SALIDA=/home/z/my-project/arnes/salida
RESUMEN=$SALIDA/bancos_finales_v6248.txt
cd "$REPO" || exit 2
mkdir -p "$SALIDA"
: > "$RESUMEN"
md5sum "$HOME/.local/share/Terraria/tModLoader/Mods/AethonMod.tmod" >> "$RESUMEN"
ROJOS=0
while read -r nombre modo segundos; do
  [ -z "$nombre" ] && continue
  bash tools/arnes_v6227.sh "$nombre" "$modo" "$segundos" > "/tmp/banco_${nombre}.log" 2>&1
  rc=$?
  [ "$rc" = "0" ] || ROJOS=$((ROJOS + 1))
  printf '%-14s ' "$nombre" >> "$RESUMEN"
  grep -m1 -o "RESUMEN: .*" "$SALIDA/${nombre}_informe.txt" >> "$RESUMEN" || echo "SIN RESUMEN" >> "$RESUMEN"
  grep -m1 "→ ARNÉS" "/tmp/banco_${nombre}.log" | sed 's/^ *//' >> "$RESUMEN"
  grep -m1 -o "excepciones ajenas a la sonda en el servidor: [0-9]*" "/tmp/banco_${nombre}.log" >> "$RESUMEN"
done <<'LISTA'
llegada240 llegada240 130
definitivo238 definitivo238 200
figuras233 figuras233 60
recuerdo222 recuerdo222 90
guardado guardado 60
vidadios vidadios 60
red red 60
vacio vacio 60
densidad densidad 240
cima244 cima244 60
hambre245 hambre245 90
fases246 fases246 170
eventos247 eventos247 60
grito247 grito247 150
burla248 burla248 60
LISTA
echo "bancos en rojo: $ROJOS" >> "$RESUMEN"
echo LISTO >> "$RESUMEN"
[ "$ROJOS" = "0" ] || exit 1
