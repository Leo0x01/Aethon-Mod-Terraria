#!/usr/bin/env bash
# respaldo_github_v6217.sh — v6.217 — SUBE AL REPO TODO LO QUE SOLO VIVE EN EL SANDBOX.
#   El reinicio borra mod/ y /tmp; lo que no está en el repo se pierde. Este script
#   copia al clon (tools/) los scripts de la v6.217, el código del arnés tal como
#   se usó (Sistema.cs + V6217.cs) y las evidencias de los bancos. Idempotente.
#   Uso: bash scripts/respaldo_github_v6217.sh && RAMA=wip/v6.217 bash scripts/sube_wip_v6215.sh "…"
set -uo pipefail
MIO=/home/z/my-project
R=$MIO/mod/Aethon-Mod-Terraria
S=$MIO/scripts
A=$MIO/arnes
L=$MIO/logs
[ -d "$R/.git" ] || { echo "[respaldo] FALLA: falta el clon (corre scripts/clona_repo_v6210.sh)"; exit 1; }
DEST=$R/tools/arnes_v6217
mkdir -p "$DEST/evidencias"

# 1) los scripts de la versión (y los dos de publicación de los que derivan los de la v6.217)
for f in "$S"/*6217*; do
  b=$(basename "$f")
  if [ -d "$f" ]; then mkdir -p "$R/tools/$b"; cp -r "$f/." "$R/tools/$b/"; else cp "$f" "$R/tools/$b"; fi
done
for b in publica_v6216.sh lee_api_v6216.py sube_wip_v6215.sh clona_repo_v6210.sh restaura_entorno_v6209.sh arnes_v6210.sh; do
  [ -f "$S/$b" ] && cp "$S/$b" "$R/tools/$b"
done

# 2) el arnés tal como se usó en la v6.217 (el lanzador vive junto al código)
cp "$A/AethonArnes/Gl.cs" "$A/AethonArnes/Sistema.cs" "$A/AethonArnes/V6217.cs" "$A/AethonArnes/build.txt" "$DEST/"
mkdir -p "$DEST/Localization"; cp "$A/AethonArnes/Localization/." "$DEST/Localization/"
cp "$S/arnes_v6210.sh" "$DEST/arnes_v6210.sh"

cat > "$DEST/LEEME.md" <<'FIN'
# El arnés de la v6.217 (sin cabezas)

El código con el que se verificó la v6.217: `Sistema.cs` (el arnés de la casa) parcheado por
`tools/patch_arnes_v6217.py` y `V6217.cs` (los bancos nuevos: el contador de RC2, el reloj del
cliente, el banco del dash y de la órbita de los ojos, y el banco del vacío).

**Tras un reinicio del sandbox** (borra `/home/z/my-project/arnes`):

    bash scripts/restaura_entorno_v6209.sh          # SDK 8.0.404 y tModLoader en /tmp
    bash scripts/clona_repo_v6210.sh                # el clon del mod
    mkdir -p /home/z/my-project/arnes
    cp -r tools/arnes_v6217/. /home/z/my-project/arnes/AethonArnes/
    cp tools/arnes_v6217/arnes_v6210.sh /home/z/my-project/scripts/
    bash tools/build_v6210.sh                       # el .tmod contra el que corre el arnés

**Los bancos** (`bash scripts/arnes_v6210.sh <nombre> <modo> <segundos> [ataque]`):

| Banco | Orden | Qué prueba |
| --- | --- | --- |
| RC2 | `… v6217_rc2 ai 100 "20"` | cada RC2 que nace queda anotado; una activación del ataque 20 = UN disparo |
| Montura | `… v6217_montura montura 100` | el reloj del buff baja como en un cliente; anillos; embestida |
| Dash y órbita | `… v6217_mbanco mbanco 13` | doble-tap, mando durante la embestida, órbita de 6 ojos |
| Vacío | `… v6217_vacio vacio 14` | inmunidad de los jefes a la Quemadura del Vacío |

`evidencias/` guarda los informes y los logs de la última corrida. Nunca correr el arnés a la
vez que una compilación del mod: el lanzador mata los procesos de compilación al arrancar.
FIN

# 3) las evidencias de los bancos
if ls "$A"/salida/v6217_* > /dev/null 2>&1; then cp "$A"/salida/v6217_* "$DEST/evidencias/"; fi
if ls "$L"/v6217_* "$L"/build_v6217.log > /dev/null 2>&1; then cp "$L"/v6217_* "$L"/build_v6217.log "$DEST/evidencias/"; fi
[ -f "$R/docs_arnes_v6217.txt" ] && git -C "$R" mv docs_arnes_v6217.txt tools/arnes_v6217/evidencias/docs_arnes_v6217.txt

# 4) jamás un token dentro del repo
if grep -rlE "github_pat_[A-Za-z0-9]|ghp_[A-Za-z0-9]{20}" "$DEST" "$R/tools"/*6217* > /dev/null 2>&1; then
  echo "[respaldo] FALLA: hay un token en lo que se iba a subir"; exit 1
fi

git -C "$R" add -A -f "$DEST" "$R/tools"/*6217* \
  "$R/tools/publica_v6216.sh" "$R/tools/lee_api_v6216.py" "$R/tools/sube_wip_v6215.sh" \
  "$R/tools/clona_repo_v6210.sh" "$R/tools/restaura_entorno_v6209.sh" "$R/tools/arnes_v6210.sh" 2>/dev/null
echo "[respaldo] preparado en el clon:"
git -C "$R" status --short | cut -c1-110 | head -40
echo "[respaldo] $(git -C "$R" status --short | wc -l) rutas · evidencias: $(ls "$DEST/evidencias" | wc -l) archivos"
