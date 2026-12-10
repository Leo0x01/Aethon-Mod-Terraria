#!/usr/bin/env bash
# publica_v6215.sh — v6.216 — LA PUBLICACIÓN COMPLETA (el procedimiento de la casa):
#   [1] comprobaciones (el .tmod es el verificado por el arnés)
#   [2] tag v6.216 + push
#   [3] release (se reutiliza si ya nació) + asset del .tmod
#   [4] verificación: md5 descargado del CDN y estado del release
# El token SOLO entra por curl -K (stdin) — jamás en argv ni impreso.
set -u
TMOD=/home/z/my-project/download/v6.216/AethonMod_v6.216.tmod
MD5_ESPERADO="8a144cb5d231980a3157c9b678411a0c"
TAG="v6.216"
REPO="Leo0x01/Aethon-Mod-Terraria"
PAT_FILE=/home/z/my-project/.secrets/github_pat.txt
TEXTOS=/home/z/my-project/scripts/textos_v6216
JSON=/tmp/release_v6215.json
RESP=/tmp/api_v6215.json
LEE=/home/z/my-project/scripts/lee_api_v6216.py
ASKPASS=/tmp/askpass_publica_v6215.sh

MD5=$(md5sum "$TMOD" | cut -d' ' -f1)
SIZE=$(stat -c%s "$TMOD")
trap 'rm -f "$JSON" "$RESP" "$ASKPASS"' EXIT
# EL EMPUJE DEL TAG usa la misma puerta del token (GIT_ASKPASS, nunca argv)
printf '#!/bin/bash\ncat %s\n' "$PAT_FILE" > "$ASKPASS"
chmod 700 "$ASKPASS"
export GIT_ASKPASS="$ASKPASS"

api() {
  local metodo=$1 url=$2
  shift 2
  curl -sS -K - -X "$metodo" "$@" "$url" <<EOF
header = "Authorization: Bearer $(tr -d '\r\n' < "$PAT_FILE")"
header = "Accept: application/vnd.github+json"
header = "X-GitHub-Api-Version: 2022-11-28"
silent
EOF
}

echo "[1/4] comprobaciones…"
echo "    tmod: $MD5 · ${SIZE} B"
[ "$MD5" = "$MD5_ESPERADO" ] || { echo "FALLA: este tmod NO es el que verificó el arnés (se esperaba $MD5_ESPERADO)"; exit 1; }
[ -s "$PAT_FILE" ] || { echo "FALLA: falta el token"; exit 1; }
COMMIT=$(git -C /home/z/my-project/mod/Aethon-Mod-Terraria rev-parse main)
REMOTO=$(git -C /home/z/my-project/mod/Aethon-Mod-Terraria ls-remote origin refs/heads/main | cut -f1)
[ "$COMMIT" = "$REMOTO" ] || { echo "FALLA: main local ($COMMIT) != origin ($REMOTO)"; exit 1; }
echo "    main = origin/main = $COMMIT"

echo "[2/4] tag $TAG…"
ETIQUETA=$(git -C /home/z/my-project/mod/Aethon-Mod-Terraria ls-remote --tags origin "refs/tags/$TAG^{}" | cut -f1)
if [ -n "$ETIQUETA" ]; then
  [ "$ETIQUETA" = "$COMMIT" ] || { echo "FALLA: el tag $TAG del remoto apunta a otro commit ($ETIQUETA)"; exit 1; }
  echo "    el tag $TAG ya está en el remoto y apunta a $COMMIT"
else
  AN=$(git -C /home/z/my-project/mod/Aethon-Mod-Terraria log -1 --format=%an)
  AE=$(git -C /home/z/my-project/mod/Aethon-Mod-Terraria log -1 --format=%ae)
  git -C /home/z/my-project/mod/Aethon-Mod-Terraria -c user.name="$AN" -c user.email="$AE" tag -a "$TAG" -m "$TAG — md5 $MD5"
  git -C /home/z/my-project/mod/Aethon-Mod-Terraria push origin "$TAG" 2>&1 | tail -1
  echo "    tag $TAG publicado"
fi

echo "[3/4] release…"
api GET "https://api.github.com/repos/$REPO/releases/tags/$TAG" -o "$RESP" || true
if ID=$(python3 "$LEE" "$RESP" release 2>/dev/null); then
  echo "    el release ya existía: id=$ID (se reutiliza)"
else
  python3 -I - "$MD5" "$SIZE" "$TEXTOS/release_v6.216.md" > "$JSON" <<'PY'
import json, sys
md5, size, ruta = sys.argv[1], sys.argv[2], sys.argv[3]
notas = open(ruta, encoding="utf-8").read().replace("{md5}", md5).replace("{size}", size).strip()
print(json.dumps({"tag_name": "v6.216", "name": "v6.216 — El Destello que Vuela como una Escoba",
                  "body": notas, "draft": False, "prerelease": False}, ensure_ascii=False))
PY
  api POST "https://api.github.com/repos/$REPO/releases" -H "Content-Type: application/json" --data-binary @"$JSON" -o "$RESP"
  ID=$(python3 "$LEE" "$RESP" release) || { echo "FALLA al crear el release: $ID"; exit 1; }
  echo "    release creado: id=$ID"
fi
ASSET="AethonMod_v6.216.tmod"
HAY_ASSET=$(python3 -I -c 'import json,sys; d=json.load(open(sys.argv[1], encoding="utf-8")); print(sum(1 for a in (d.get("assets") or []) if a.get("name")==sys.argv[2]))' "$RESP" "$ASSET")
if [ "$HAY_ASSET" = 1 ]; then
  echo "    el asset $ASSET ya estaba subido (no se repite)"
else
  api POST "https://uploads.github.com/repos/$REPO/releases/$ID/assets?name=$ASSET" -H "Content-Type: application/octet-stream" --data-binary @"$TMOD" -o "$RESP"
  python3 "$LEE" "$RESP" asset || { echo "FALLA al subir el asset"; exit 1; }
  echo "    asset subido: $ASSET"
fi
URL="https://github.com/$REPO/releases/download/$TAG/$ASSET"

echo "[4/4] verificación…"
sleep 5
curl -sSL --max-time 240 -o /tmp/tmod_descargado_v6215.tmod "$URL"
MD5B=$(md5sum /tmp/tmod_descargado_v6215.tmod | cut -d' ' -f1)
rm -f /tmp/tmod_descargado_v6215.tmod
[ "$MD5" = "$MD5B" ] && echo "    md5 del CDN OK ($MD5B)" || { echo "FALLA: el md5 descargado es $MD5B"; exit 1; }
api GET "https://api.github.com/repos/$REPO/releases/tags/$TAG" -o "$RESP"
python3 "$LEE" "$RESP" estado "$MD5" "$SIZE" "$ASSET" || { echo "FALLA: el release no está publicado con su único asset"; exit 1; }
echo "PUBLICADO: $URL"
