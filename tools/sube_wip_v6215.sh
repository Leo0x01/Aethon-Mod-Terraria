#!/usr/bin/env bash
# sube_wip_v6215.sh — SUBE EL TRABAJO A GITHUB EN CUANTO HAY ALGO NUEVO (respaldo).
#   bash scripts/sube_wip_v6215.sh [mensaje del commit]
#   RAMA=wip/v6.215 bash scripts/sube_wip_v6215.sh "…"
#
# El reinicio del sandbox borra el clon del mod y todo lo que no esté en GitHub.
# Este script confirma LO QUE HAYA EN EL CLON (sin filtrar) en una rama de
# respaldo y la sube. La rama «main» solo se toca al final, con la versión
# verificada (publicar). Reanudable: si no hay cambios, solo comprueba.
# El token vive SOLO en .secrets/github_pat.txt y se inyecta por GIT_ASKPASS:
# jamás en la línea de comandos, jamás impreso.
set -euo pipefail
REPO=/home/z/my-project/mod/Aethon-Mod-Terraria
RAMA=${RAMA:-wip/v6.215}
MENSAJE=${1:-"wip v6.215: respaldo del trabajo en curso"}
PAT_FILE=/home/z/my-project/.secrets/github_pat.txt
[ -s "$PAT_FILE" ] || { echo "[wip] FALLA: falta el token"; exit 1; }
[ -d "$REPO/.git" ] || { echo "[wip] FALLA: falta el clon (corre scripts/clona_repo_v6210.sh)"; exit 1; }
ASKPASS=$(mktemp /tmp/askpass_v6215.XXXXXX)
trap 'rm -f "$ASKPASS"' EXIT
printf '#!/bin/sh\ncat %s\n' "$PAT_FILE" > "$ASKPASS"
chmod 700 "$ASKPASS"

cd "$REPO"
git fetch -q origin
if ! git rev-parse --verify -q "refs/heads/$RAMA" > /dev/null; then
  if git rev-parse --verify -q "refs/remotes/origin/$RAMA" > /dev/null; then
    git checkout -q -b "$RAMA" "origin/$RAMA"
  else
    git checkout -q -b "$RAMA"
  fi
  echo "[wip] rama $RAMA creada"
else
  git checkout -q "$RAMA"
fi

if git diff --quiet && git diff --cached --quiet && [ -z "$(git ls-files --others --exclude-standard)" ]; then
  echo "[wip] nada nuevo que confirmar en $RAMA"
else
  git add -A
  AN=$(git log -1 --format=%an); AE=$(git log -1 --format=%ae)
  git -c user.name="$AN" -c user.email="$AE" -c credential.helper= commit -q -m "$MENSAJE"
  echo "[wip] commit $(git rev-parse --short HEAD): $(git show --stat --format= HEAD | tail -1 | sed 's/^ *//')"
fi

GIT_ASKPASS="$ASKPASS" GIT_TERMINAL_PROMPT=0 git -c credential.helper= push -q -u origin "$RAMA"
REMOTO=$(git ls-remote origin "refs/heads/$RAMA" | cut -f1)
[ -n "$REMOTO" ] || { echo "[wip] FALLA: la rama no aparece en el remoto"; exit 1; }
if [ "$REMOTO" = "$(git rev-parse HEAD)" ]; then
  echo "[wip] EN GITHUB ✔ $RAMA = $(git rev-parse --short HEAD)"
else
  echo "[wip] el remoto tiene $(echo "$REMOTO" | cut -c1-7) y el clon $(git rev-parse --short HEAD): revisar"; exit 1
fi
