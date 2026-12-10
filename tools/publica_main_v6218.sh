#!/usr/bin/env bash
# publica_main_v6218.sh — v6.218 — main avanza (SOLO avance rápido) hasta
# wip/v6.218 y se sube. El token solo entra por GIT_ASKPASS: jamás en argv.
set -uo pipefail
REPO=/home/z/my-project/mod/Aethon-Mod-Terraria
PAT_FILE=/home/z/my-project/.secrets/github_pat.txt
[ -s "$PAT_FILE" ] || { echo "[main] FALLA: falta el token"; exit 1; }
ASKPASS=$(mktemp /tmp/askpass_v6218.XXXXXX)
trap 'rm -f "$ASKPASS"' EXIT
printf '#!/bin/sh\ncat %s\n' "$PAT_FILE" > "$ASKPASS"
chmod 700 "$ASKPASS"
cd "$REPO" || exit 1
git checkout -q main || { echo "[main] FALLA: no se pudo cambiar a main"; exit 1; }
git merge -q --ff-only wip/v6.218 || { echo "[main] FALLA: main no avanza rápido hasta wip/v6.218"; exit 1; }
GIT_ASKPASS="$ASKPASS" GIT_TERMINAL_PROMPT=0 git -c credential.helper= push -q origin main 2>&1 | grep -vE "github_pat|ghp_|token" | tail -2
REMOTO=$(GIT_ASKPASS="$ASKPASS" GIT_TERMINAL_PROMPT=0 git -c credential.helper= ls-remote origin refs/heads/main | cut -f1)
if [ -n "$REMOTO" ] && [ "$REMOTO" = "$(git rev-parse HEAD)" ]; then
  echo "[main] EN GITHUB ✔ main = $(git rev-parse --short HEAD)"
else
  echo "[main] FALLA: main remoto (${REMOTO:0:8}) no es el commit local"; exit 1
fi
