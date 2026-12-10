#!/usr/bin/env bash
# respaldo_auditoria_v6218.sh — v6.218 — SUBE AL REPO LA AUDITORÍA.
#   El reinicio del sandbox borra el clon; este script copia a tools/ los scripts
#   de la auditoría (todo lo que lleva «6218» en el nombre) y sus evidencias
#   (los logs de logs/). Idempotente. Después:
#     RAMA=wip/v6.218 bash scripts/sube_wip_v6215.sh "…"
set -uo pipefail
MIO=/home/z/my-project
R=$MIO/mod/Aethon-Mod-Terraria
S=$MIO/scripts
L=$MIO/logs
[ -d "$R/.git" ] || { echo "[auditoría] FALLA: falta el clon (corre scripts/clona_repo_v6210.sh)"; exit 1; }
DEST=$R/tools/auditoria_v6218
mkdir -p "$DEST/evidencias"

# 1) los scripts de la auditoría
for f in "$S"/*6218*; do
  [ -e "$f" ] || continue
  b=$(basename "$f")
  if [ -d "$f" ]; then mkdir -p "$R/tools/$b"; cp -r "$f/." "$R/tools/$b/"; else cp "$f" "$R/tools/$b"; fi
done

# 2) las evidencias
for f in "$L"/*6218*; do
  [ -e "$f" ] || continue
  cp "$f" "$DEST/evidencias/"
done
if [ -f "$R/tools/auditoria_v6218.log" ]; then mv "$R/tools/auditoria_v6218.log" "$DEST/evidencias/"; fi

# 3) jamás un token dentro del repo
if grep -rlE "github_pat_[A-Za-z0-9]|ghp_[A-Za-z0-9]{20}" "$DEST" "$R"/tools/*6218* > /dev/null 2>&1; then
  echo "[auditoría] FALLA: hay un token en lo que se iba a subir"; exit 1
fi

git -C "$R" add -A -f "$DEST" "$R"/tools/*6218* 2>/dev/null
echo "[auditoría] preparado en el clon: $(git -C "$R" status --short | wc -l) rutas · evidencias: $(ls "$DEST/evidencias" | wc -l) archivos"
