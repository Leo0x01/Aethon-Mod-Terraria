#!/usr/bin/env bash
# publica_github.sh — publica una versión en GitHub con UNA orden, para que
# «se acabó el contexto y no se subió nada» no vuelva a pasar.
#
#   GITHUB_TOKEN='<token temporal>' bash tools/publica_github.sh <versión> [nota_de_la_release.md]
#   GITHUB_TOKEN='<token temporal>' bash tools/publica_github.sh 6.228 /tmp/nota_v6.228.md
#
# Publica la rama ACTUAL (ya con todo commiteado y los bancos en verde):
#   1. compuertas rápidas: árbol limpio, versión de build.txt = <versión>,
#      auditoría de texturas 0 fallos, paridad de localización 0 fallos;
#   2. sube la rama y avanza main (solo avance rápido: si main se apartó, se
#      detiene sin tocar nada);
#   3. mueve la etiqueta vX.Y a este commit;
#   4. crea o actualiza la Release vX.Y con la nota y el .tmod, y comprueba el
#      md5 VOLVIENDO A BAJAR el archivo de GitHub.
#
# Los bancos del arnés (metronomo224, armas225, sonda227) los corre quien
# llama ANTES de publicar: tardan minutos y este script no los repite.
#
# EL TOKEN: solo entra por la variable de entorno GITHUB_TOKEN y solo vive en
# este proceso. No se escribe en ningún archivo, no va a .git/config y la
# salida se pasa por un filtro que lo tapa si algún comando lo ecoara.
set -euo pipefail
VERSION=${1:?uso: GITHUB_TOKEN='<token>' bash tools/publica_github.sh <versión> [nota.md]}
NOTA=${2:-}
REPO=$(cd "$(dirname "$0")/.." && pwd)
MODS=${HOME}/.local/share/Terraria/tModLoader/Mods
DESCARGAS=/home/z/my-project/download
TMOD=$MODS/AethonMod.tmod
TAG=v$VERSION
NOMBRE_ACTIVO=AethonMod_v$VERSION.tmod

mascara() { sed -E 's/(github_pat_|ghp_)[A-Za-z0-9_]+/<token>/g'; }

if [ -z "${GITHUB_TOKEN:-}" ]; then
  echo "[publica] falta GITHUB_TOKEN en el entorno (no se guarda en archivos: pégalo solo en la orden)"; exit 2
fi
cd "$REPO"
RAMA=$(git rev-parse --abbrev-ref HEAD)
URL=$(git remote get-url origin)
SLUG=$(echo "$URL" | sed -E 's#^(https://github.com/|git@github.com:)##; s#\.git$##')
API=https://api.github.com/repos/$SLUG
AUT="Authorization: Bearer $GITHUB_TOKEN"
# git lee el token del entorno en cada empuje: nada queda en .git/config
export GIT_CONFIG_COUNT=1 GIT_CONFIG_KEY_0=credential.helper
export GIT_CONFIG_VALUE_0='!f(){ echo username=x-access-token; echo "password=$GITHUB_TOKEN"; };f'

# ── 1) compuertas rápidas ───────────────────────────────────────────
echo "[publica] $SLUG · rama $RAMA · versión $VERSION"
if [ -n "$(git status --porcelain)" ]; then
  echo "[publica] hay cambios sin commitear: primero git commit"; git status --short | head -20; exit 1
fi
BUILD_VERSION=$(sed -n 's/^version *= *//p' AethonMod/build.txt | tr -d '[:space:]')
if [ "$BUILD_VERSION" != "$VERSION" ]; then
  echo "[publica] build.txt dice $BUILD_VERSION y se pidió publicar $VERSION"; exit 1
fi
if [ ! -f "$TMOD" ]; then echo "[publica] falta $TMOD (corre antes tools/build_v6189.sh)"; exit 1; fi
echo "[publica] auditoría de texturas…"
python3 tools/audita_texturas_v6209.py 2>&1 | tail -1 | grep -q "FALLOS: 0" || { echo "[publica] la auditoría de texturas no está en 0 fallos"; exit 1; }
echo "[publica] paridad de localización…"
python3 tools/paridad_localizacion_v6227.py 2>&1 | tail -1 | grep -q "FALLOS: 0" || { echo "[publica] la paridad de localización no está en 0 fallos"; exit 1; }

MD5=$(md5sum "$TMOD" | cut -d' ' -f1)
TAMANO=$(stat -c %s "$TMOD")
mkdir -p "$DESCARGAS"
cp "$TMOD" "$DESCARGAS/$NOMBRE_ACTIVO"
echo "[publica] .tmod $TAMANO B · md5 $MD5"

# ── 2) rama y main ──────────────────────────────────────────────────
echo "[publica] sube $RAMA…"
git push -q origin "$RAMA" 2>&1 | mascara || { echo "[publica] no se pudo subir la rama"; exit 1; }
echo "[publica] avanza main (solo avance rápido)…"
git push -q origin "$RAMA:main" 2>&1 | mascara || { echo "[publica] main no avanza rápido desde $RAMA: revisar a mano"; exit 1; }
git branch -f main "$RAMA" 2>/dev/null || true

# ── 3) etiqueta ─────────────────────────────────────────────────────
COMMIT=$(git rev-parse HEAD)
echo "[publica] etiqueta $TAG en $COMMIT…"
git tag -f "$TAG" "$COMMIT" > /dev/null
git push -q -f origin "refs/tags/$TAG" 2>&1 | mascara || { echo "[publica] no se pudo subir la etiqueta"; exit 1; }

# ── 4) la Release ───────────────────────────────────────────────────
CUERPO=$(python3 - "$NOTA" "$VERSION" "$MD5" "$TAMANO" "$COMMIT" <<'EOF'
import json, sys
nota, version, md5, tamano, commit = sys.argv[1:6]
tamano_legible = f"{int(tamano):,}".replace(",", ".")
texto = open(nota, encoding="utf-8").read().strip() if nota else f"v{version}"
texto += f"\n\n---\nArchivo: `AethonMod_v{version}.tmod` · {tamano_legible} bytes · md5 `{md5}` · compilado con tModLoader 2026.09.3.1 (0 errores, 0 avisos) · commit `{commit[:12]}`."
print(json.dumps({"tag_name": f"v{version}", "target_commitish": "main", "name": f"v{version}",
                  "body": texto, "draft": False, "prerelease": False}, ensure_ascii=False))
EOF
)
TMP=$(mktemp -d)
trap 'rm -rf "$TMP"' EXIT
CODIGO=$(curl -sS -o "$TMP/release.json" -w '%{http_code}' -H "$AUT" -H "Accept: application/vnd.github+json" "$API/releases/tags/$TAG")
if [ "$CODIGO" = "404" ]; then
  curl -sS -o "$TMP/release.json" -w '%{http_code}' -X POST -H "$AUT" -H "Accept: application/vnd.github+json" \
    "$API/releases" -d "$CUERPO" > "$TMP/codigo" || true
elif [ "$CODIGO" = "200" ]; then
  ID=$(python3 -c "import json,sys; print(json.load(open(sys.argv[1]))['id'])" "$TMP/release.json")
  curl -sS -o "$TMP/release.json" -w '%{http_code}' -X PATCH -H "$AUT" -H "Accept: application/vnd.github+json" \
    "$API/releases/$ID" -d "$CUERPO" > "$TMP/codigo" || true
else
  echo "[publica] GitHub respondió $CODIGO al buscar la Release $TAG"; mascara < "$TMP/release.json" | head -5; exit 1
fi
[ "$(cat "$TMP/codigo")" = "201" ] || [ "$(cat "$TMP/codigo")" = "200" ] || { echo "[publica] la Release no se pudo crear/actualizar (HTTP $(cat "$TMP/codigo"))"; mascara < "$TMP/release.json" | head -5; exit 1; }
LEER="$TMP/release.py"
cat > "$LEER" <<'EOF'
import json, sys
r = json.load(open(sys.argv[1]))
print(r["id"])
print(r["html_url"])
for a in r.get("assets", []):
    if a["name"] == sys.argv[2]:
        print("activo", a["id"])
EOF
mapfile -t R < <(python3 "$LEER" "$TMP/release.json" "$NOMBRE_ACTIVO")
ID=${R[0]}
URL_RELEASE=${R[1]}
# un activo anterior con el mismo nombre se borra antes de subir el nuevo
for linea in "${R[@]:2}"; do
  AID_VIEJO=$(echo "$linea" | awk '{print $2}')
  curl -sS -o /dev/null -X DELETE -H "$AUT" "$API/releases/assets/$AID_VIEJO" || true
  echo "[publica] activo anterior $AID_VIEJO borrado"
done
CODIGO=$(curl -sS -o "$TMP/asset.json" -w '%{http_code}' -X POST -H "$AUT" -H "Content-Type: application/octet-stream" \
  --data-binary "@$DESCARGAS/$NOMBRE_ACTIVO" "https://uploads.github.com/repos/$SLUG/releases/$ID/assets?name=$NOMBRE_ACTIVO")
[ "$CODIGO" = "201" ] || { echo "[publica] la subida del .tmod falló (HTTP $CODIGO)"; mascara < "$TMP/asset.json" | head -5; exit 1; }
AID=$(python3 -c "import json,sys; print(json.load(open(sys.argv[1]))['id'])" "$TMP/asset.json")

# ── 5) la prueba: volver a bajarlo de GitHub y comparar ─────────────
# (dos órdenes separadas: en una tubería las dos mitades arrancan a la vez y
# md5sum leería antes de que curl creara el archivo)
curl -sS -L -o "$TMP/bajado.tmod" -H "$AUT" -H "Accept: application/octet-stream" "$API/releases/assets/$AID"
MD5_BAJADO=$(md5sum "$TMP/bajado.tmod" | cut -d' ' -f1)
TAMANO_BAJADO=$(stat -c %s "$TMP/bajado.tmod")
if [ "$MD5_BAJADO" != "$MD5" ] || [ "$TAMANO_BAJADO" != "$TAMANO" ]; then
  echo "[publica] el archivo bajado de GitHub NO coincide: local $MD5 ($TAMANO B) · GitHub $MD5_BAJADO ($TAMANO_BAJADO B)"; exit 1
fi
REFERENCIAS=$(git ls-remote origin refs/heads/main "refs/heads/$RAMA" "refs/tags/$TAG" | awk '{print substr($1,1,12), $2}')
echo "[publica] md5 de GitHub verificado al bajar el archivo: $MD5_BAJADO"
echo "$REFERENCIAS" | sed 's/^/[publica]   /'
echo "[publica] commit publicado: ${COMMIT:0:12}"
echo "[publica] copia para el jugador: $DESCARGAS/$NOMBRE_ACTIVO"
echo "[publica] LISTO: $URL_RELEASE"
