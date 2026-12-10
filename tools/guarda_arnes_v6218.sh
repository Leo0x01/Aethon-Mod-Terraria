#!/usr/bin/env bash
# guarda_arnes_v6218.sh — v6.218 — DEJA EL ARNÉS DE LA v6.218 DENTRO DEL REPO.
#   Copia el código del arnés (los dos bancos nuevos: «guardado» y «red») y los
#   informes de su última corrida a tools/arnes_v6218/. Idempotente. Después:
#     bash scripts/respaldo_auditoria_v6218.sh
#     RAMA=wip/v6.218 bash scripts/sube_wip_v6215.sh "…"
set -uo pipefail
MIO=/home/z/my-project
R=$MIO/mod/Aethon-Mod-Terraria
A=$MIO/arnes/AethonArnes
S=$MIO/scripts
L=$MIO/logs
O=$MIO/arnes/salida
DEST=$R/tools/arnes_v6218
[ -d "$R/.git" ] || { echo "[arnés] FALLA: falta el clon"; exit 1; }
[ -f "$A/V6218.cs" ] || { echo "[arnés] FALLA: falta el arnés local ($A)"; exit 1; }
mkdir -p "$DEST/evidencias" "$DEST/Localization"
cp "$A/Gl.cs" "$A/Sistema.cs" "$A/V6217.cs" "$A/V6218.cs" "$A/build.txt" "$DEST/"
cp "$A"/Localization/*.hjson "$DEST/Localization/" 2>/dev/null
cp "$S/arnes_v6210.sh" "$S/bancos_v6218.sh" "$DEST/" 2>/dev/null

# las evidencias: los informes del arnés (no los logs del servidor, que pesan
# cientos de KB cada uno; el recuento de sus excepciones va en bancos_v6218.log)
for f in "$O"/v6218_*_informe.txt; do
  [ -e "$f" ] || continue
  cp "$f" "$DEST/evidencias/"
done
for f in "$L"/*6218*.log "$L"/v6218_*_arnes.log; do
  [ -e "$f" ] || continue
  cp "$f" "$DEST/evidencias/"
done
# y a logs/ con «6218» en el nombre, para que el respaldo de la auditoría los suba
for f in "$O"/v6218_guardado_antes_informe.txt "$O"/v6218_red_antes_informe.txt; do
  [ -e "$f" ] || continue
  cp "$f" "$L/arnes_v6218_sin_corregir_$(basename "$f" | sed 's/^v6218_//')"
done
if grep -rlE "github_pat_[A-Za-z0-9]|ghp_[A-Za-z0-9]{20}" "$DEST" > /dev/null 2>&1; then
  echo "[arnés] FALLA: hay un token en lo que se iba a subir"; exit 1
fi
git -C "$R" add -A -f "$DEST" 2>/dev/null
echo "[arnés] guardado en el clon: $(ls "$DEST" | wc -l) archivos · $(ls "$DEST/evidencias" | wc -l) evidencias"
