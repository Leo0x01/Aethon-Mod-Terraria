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
# los de publicación y lanzamiento de los que derivan los de la v6.217, y los
# lectores de la IL de tModLoader.dll (sus nombres no llevan el número de versión)
for b in publica_v6216.sh lee_api_v6216.py lee_reloj_tml.py lee_arrays_tml.py lee_cuenta_ids_tml.py lee_token_tml.py lee_crea_jugadores_tml.py sube_wip_v6215.sh clona_repo_v6210.sh restaura_entorno_v6209.sh arnes_v6210.sh; do
  [ -f "$S/$b" ] && cp "$S/$b" "$R/tools/$b"
done

# 2) el arnés tal como se usó en la v6.217 (el lanzador vive junto al código)
cp "$A/AethonArnes/Gl.cs" "$A/AethonArnes/Sistema.cs" "$A/AethonArnes/V6217.cs" "$A/AethonArnes/build.txt" "$DEST/"
mkdir -p "$DEST/Localization"; cp -r "$A/AethonArnes/Localization/." "$DEST/Localization/"
cp "$S/arnes_v6210.sh" "$DEST/arnes_v6210.sh"

cat > "$DEST/LEEME.md" <<'FIN'
# El arnés de la v6.217 (sin cabezas)

El código con el que se verificó la v6.217: `Sistema.cs` (el arnés de la casa) parcheado por
`tools/patch_arnes_v6217.py` y `tools/patch_arnes_v6217b.py`, y `V6217.cs` (los bancos nuevos:
el contador de RC2, el reloj del cliente, el banco del dash y de la órbita de los ojos, y el
banco del vacío), al que se fueron sumando parches (en este orden, cada uno sobre el anterior;
todos son "todo o nada" y avisan si ya estaban aplicados):

| Parche | Qué añade al banco |
| --- | --- |
| `patch_arnes_v6217c.py` | el banco de la órbita cuenta las IA de cada ojo y la separación mínima entre disparos |
| `patch_arnes_v6217d.py` | el diagnóstico de los ojos (índice, error, retraso y velocidad, ojo por ojo) |
| `patch_arnes_v6217e.py` | el contador de IA y la prueba del hueco 0 |
| `patch_arnes_v6217f.py` | los ganchos PreAI y PostAI: reloj, velocidad y distancia al puesto antes y después de la IA |
| `patch_arnes_v6217g.py` | el reloj se presta en PreAI y se retira el relleno del hueco 0 |
| `patch_arnes_v6217h.py` | el diagnóstico del aliado: número del buff, largos de los arreglos de buffs y condiciones del reparto |
| `patch_arnes_v6217i.py` | el aliado nace como un jugador conectado de verdad; el testigo del hueco sin conectar; el veredicto del RC2 conoce la activación cortada por un cambio de fase |
| `patch_arnes_v6217j.py` | el hueco del aliado trae conector de red (el mod le manda sus ecos de red) |
| `patch_arnes_v6217k.py` | el testigo del hueco sin conectar es de solo lectura (la excepción a propósito ensuciaba el log del servidor) |

**El reloj prestado.** En el servidor sin cabezas `Main.GlobalTimeWrappedHourly` se queda en 0
(lo fija `Main.DoUpdate` cada tick desde `GameTime`, y ese bucle no corre en el arnés). Como la
órbita de los ojos gira con ese reloj, el banco de la órbita (`mbanco`) le presta uno antes de la
IA de cada ojo: 1/60 por tick desde t=360 y un salto de 2 s en t=480, para probar que los ojos
responden. El préstamo vive en el gancho `PreAI` porque el gancho `AI` del arnés corre después
de la IA del mod: prestado ahí, el primer ojo de cada tick entraba con el reloj natural y se
quedaba clavado en su puesto (un hueco de la rueda que no era un fallo del mod). En una partida
real el juego fija el reloj una vez por tick, antes de cualquier ojo.

**El aliado del banco.** El objeto que el arranque deja en cada hueco de jugador nace ANTES de
cargar los mods y su `buffImmune` mide el largo original del juego (355); el buff de la Presencia
Estelar es el 373, así que `AddBuff` revienta y el reparto del mod (que está protegido contra
eso) lo salta. Eso es lo que le pasa a un hueco sin conectar; cuando un cliente se conecta de
verdad el juego vuelve a crear el jugador del hueco (`MessageBuffer.GetData` y
`RemoteClient.Reset`: `Main.player[n] = new Player()`), y ese jugador ya trae el largo de los
buffs del mod. Desde el parche i el banco hace lo mismo (por eso el aliado recibe la Presencia) y
desde el parche j le pone conector de red, porque el juego pasa a actualizarlo y el mod le manda
sus ecos con `ModPacket.Send(1)`.

**Los lectores de la IL** (necesitan `pip install dnfile dncil`; solo leen `tModLoader.dll`):
`tools/lee_reloj_tml.py` (quién escribe el reloj), `tools/lee_crea_jugadores_tml.py` (quién
llama al constructor de `Player`), `tools/lee_arrays_tml.py` (el largo de `buffType` y
`buffImmune`), `tools/lee_cuenta_ids_tml.py` (quién escribe `BuffID.Count`) y
`tools/lee_token_tml.py` (un método con el dueño de cada token; `*` como tipo busca una
instrucción en todo el ensamblado).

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
if ls "$L"/v6217_* "$L"/build_v6217*.log > /dev/null 2>&1; then cp "$L"/v6217_* "$L"/build_v6217*.log "$DEST/evidencias/"; fi
[ -f "$R/docs_arnes_v6217.txt" ] && git -C "$R" mv docs_arnes_v6217.txt tools/arnes_v6217/evidencias/docs_arnes_v6217.txt

# 4) jamás un token dentro del repo
if grep -rlE "github_pat_[A-Za-z0-9]|ghp_[A-Za-z0-9]{20}" "$DEST" "$R/tools"/*6217* > /dev/null 2>&1; then
  echo "[respaldo] FALLA: hay un token en lo que se iba a subir"; exit 1
fi

git -C "$R" add -A -f "$DEST" "$R/tools"/*6217* \
  "$R/tools/publica_v6216.sh" "$R/tools/lee_api_v6216.py" "$R/tools/sube_wip_v6215.sh" \
  "$R/tools/clona_repo_v6210.sh" "$R/tools/restaura_entorno_v6209.sh" "$R/tools/arnes_v6210.sh" "$R"/tools/lee_*_tml.py 2>/dev/null
echo "[respaldo] preparado en el clon:"
git -C "$R" status --short | cut -c1-110 | head -40
echo "[respaldo] $(git -C "$R" status --short | wc -l) rutas · evidencias: $(ls "$DEST/evidencias" | wc -l) archivos"
