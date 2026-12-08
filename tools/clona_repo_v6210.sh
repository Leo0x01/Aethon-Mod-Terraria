#!/usr/bin/env bash
# clona_repo_v6210.sh — vuelve a traer el repositorio del mod (el recycle del sandbox
# borra mod/ entre turnos; .git de la casa NO guarda el repo del mod).
# Uso: bash scripts/clona_repo_v6210.sh
# Sale 0 solo si el clon existe y su HEAD es el de origin/main.
set -uo pipefail
DEST=/home/z/my-project/mod/Aethon-Mod-Terraria
URL=https://github.com/Leo0x01/Aethon-Mod-Terraria.git
mkdir -p /home/z/my-project/mod
if [ -d "$DEST/.git" ]; then
  echo "[repo] ya está: $(git -C "$DEST" log --oneline -1 | cut -c1-70)"
  exit 0
fi
# El repo es público: el clon es anónimo y nunca toca el token.
GIT_TERMINAL_PROMPT=0 git clone --quiet "$URL" "$DEST" || { echo "[repo] FALLÓ el clon anónimo"; exit 1; }
echo "[repo] clon anónimo ✔ — $(git -C "$DEST" log --oneline -1 | cut -c1-90)"
echo "[repo] commits: $(git -C "$DEST" rev-list --count HEAD) · rama: $(git -C "$DEST" rev-parse --abbrev-ref HEAD)"
[ "$(git -C "$DEST" rev-parse HEAD)" = "$(git -C "$DEST" rev-parse origin/main)" ] || { echo "[repo] HEAD ≠ origin/main"; exit 1; }
exit 0
