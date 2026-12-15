#!/usr/bin/env bash
# arnes_v6227.sh — v6.227 — EL ARNÉS DE SIMULACIÓN contra el .tmod recién construido.
#
#   bash tools/arnes_v6227.sh [nombre] [modo] [segundos] [lista_de_ataques]
#   bash tools/arnes_v6227.sh metronomo224 metronomo224 60     # 57 comprobaciones del cubo
#   bash tools/arnes_v6227.sh armas225 armas225 30             # 9 comprobaciones de las armas
#   bash tools/arnes_v6227.sh sonda227 sonda227 30             # la sonda del cubo (GPU: NO MEDIBLE aquí)
#
# El arnés (AethonArnes, en tools/arnes_v6224/) corre DENTRO de un servidor
# dedicado de tModLoader con AethonMod cargado. Se compila contra el
# AethonMod.tmod que haya en la carpeta de mods (el que deja tools/build_v6189.sh),
# el servidor pelea con el banco pedido y el veredicto sale del informe
# «RESUMEN: N comprobaciones · BIEN · MAL · NO MEDIBLE».
#
# El servidor dedicado no tiene ventana gráfica: su dispositivo es de software
# y el Effect de FNA no compila en él, así que todo lo que es píxeles de GPU
# sale NO MEDIBLE (la sonda lo dice; no es un fallo del mod).
set -u
NOMBRE=${1:-metronomo224}
MODO=${2:-metronomo224}
SEGUNDOS=${3:-60}
ATAQUES=${4:-}
REPO=$(cd "$(dirname "$0")/.." && pwd)
# tModLoader nombra el .tmod por la CARPETA que compila: el arnés tiene que
# vivir en una carpeta llamada «AethonArnes». La copia buena es la del repo
# (tools/arnes_v6224/) y cada corrida vuelve a crear la carpeta de trabajo a
# partir de ella, para que nunca haya dos versiones del arnés a la mano.
bash "$REPO/tools/restaura_arnes_v6227.sh" > /dev/null || { echo "ARNÉS: no se pudo restaurar la carpeta de trabajo"; exit 2; }
ARNES=${ARNES_CARPETA:-/home/z/my-project/arnes/AethonArnes}
SALIDA=${ARNES_SALIDA:-/home/z/my-project/arnes/salida}
MODS=$HOME/.local/share/Terraria/tModLoader/Mods
WORLDS=$HOME/.local/share/Terraria/tModLoader/Worlds
LOG=/tmp/arnes_server_v6227.log
BLOG=/tmp/arnes_build_v6227.log
mkdir -p "$SALIDA" "$MODS" "$WORLDS" /tmp/xdg && chmod 700 /tmp/xdg
export XDG_RUNTIME_DIR=/tmp/xdg
export DOTNET_ROOT=${DOTNET_ROOT:-/tmp/sdk} PATH=/tmp/sdk:$PATH
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

if [ ! -f "$MODS/AethonMod.tmod" ]; then echo "ARNÉS: falta $MODS/AethonMod.tmod (corre antes tools/build_v6189.sh)"; exit 2; fi
pkill -9 -f "tModLoader.dll -server" 2>/dev/null; pkill -9 -f "tModLoader.dll -build" 2>/dev/null; sleep 1

# ── 1) compilar el arnés contra el AethonMod.tmod nuevo ─────────────
echo "[arnés] compilando el arnés contra AethonMod.tmod ($(md5sum "$MODS/AethonMod.tmod" | cut -c1-12))…"
rm -f "$MODS/AethonArnes.tmod"; rm -rf "$ARNES/bin" "$ARNES/obj"
: > /tmp/tml/tModLoader-Logs/Natives.log 2>/dev/null
( cd /tmp/tml && setsid nohup bash start-tModLoader.sh -build "$ARNES" > "$BLOG" 2>&1 < /dev/null & )
LISTO=0
for i in $(seq 1 84); do   # hasta 7 min
  sleep 5
  if [ -f "$MODS/AethonArnes.tmod" ] && grep -q "Compilation finished" "$BLOG" 2>/dev/null; then
    sleep 3; LISTO=1; break
  fi
  if grep -q -E "error CS|Build failed|failed with" "$BLOG" /tmp/tml/tModLoader-Logs/Natives.log 2>/dev/null; then break; fi
done
pkill -9 -f "tModLoader.dll -build" 2>/dev/null; pkill -9 -f "AethonArnes.csproj" 2>/dev/null; sleep 1
if [ "$LISTO" != 1 ] || [ ! -f "$MODS/AethonArnes.tmod" ]; then
  echo "[arnés] el arnés NO compiló:"; grep -h -E "error CS|Build failed|failed" "$BLOG" /tmp/tml/tModLoader-Logs/Natives.log 2>/dev/null | sort -u | head -20
  exit 2
fi
grep -E "Compilation finished" "$BLOG" | tail -1 | sed 's/^/[arnés] /'

# ── 2) el servidor con los dos mods ─────────────────────────────────
printf '[ "AethonMod", "AethonArnes" ]\n' > "$MODS/enabled.json"
rm -f "$LOG"
SEMILLA=""
if [ "$MODO" = "banco" ]; then
  SEMILLA="-seed 62150612"
  rm -f "$WORLDS/Banco.wld" "$WORLDS/Banco.twld"   # sin mundo viejo: nace limpio con la semilla
fi
( cd /tmp/tml && ARNES_MODO="$MODO" ARNES_NOMBRE="$NOMBRE" ARNES_SEGUNDOS="$SEGUNDOS" ARNES_FASE2_SEG=25 ARNES_FASE3_SEG=45 \
    ARNES_CADA=30 ARNES_RAIZ_MOD="$REPO/AethonMod" ARNES_ATAQUE="$ATAQUES" \
    setsid nohup bash start-tModLoaderServer.sh -nosteam -world "$WORLDS/Banco.wld" -autocreate 1 -maxplayers 1 $SEMILLA \
    > "$LOG" 2>&1 < /dev/null & )
echo "[arnés] servidor lanzado · modo=$MODO · $SEGUNDOS s de pelea · ataques forzados: ${ATAQUES:-ninguno}"

# ── 3) esperar ARNES_FIN (hasta 10 min) ─────────────────────────────
FIN=""
for i in $(seq 1 120); do
  sleep 5
  if grep -q "ARNES_FIN" "$LOG" 2>/dev/null; then FIN=$(grep -o "ARNES_FIN [0-9-]*" "$LOG" | tail -1); break; fi
  if ! pgrep -f "tModLoader.dll -server" > /dev/null; then break; fi
done
pkill -9 -f "tModLoader.dll -server" 2>/dev/null
sleep 1
cp "$LOG" "$SALIDA/${NOMBRE}_servidor.log" 2>/dev/null
cp /tmp/tml/tModLoader-Logs/server.log "$SALIDA/${NOMBRE}_server.log" 2>/dev/null

# ── 4) el veredicto ─────────────────────────────────────────────────
INFORME=$SALIDA/${NOMBRE}_informe.txt
RESUMEN=$(grep "RESUMEN:" "$INFORME" 2>/dev/null | tail -1)
BIEN=$(echo "$RESUMEN" | grep -o "BIEN [0-9]*" | grep -o "[0-9]*$")
MAL=$(echo "$RESUMEN" | grep -o "MAL [0-9]*" | grep -o "[0-9]*$")
SIN_MEDIR=$(echo "$RESUMEN" | grep -o "NO MEDIBLE [0-9]*" | grep -o "[0-9]*$")
TOTAL=$(echo "$RESUMEN" | grep -o "RESUMEN: [0-9]*" | grep -o "[0-9]*$")
# Las líneas con «Exception» que el arnés ESCRIBE sobre la sonda (el
# dispositivo de software del servidor no compila el Effect de FNA) son
# esperadas en sonda227; cualquier otra excepción es del mod y es roja.
EXCEPCIONES=$(grep "Exception" "$LOG" 2>/dev/null | grep -v -c "SONDA227")
echo
echo "════ EL VEREDICTO DEL ARNÉS ($NOMBRE · modo $MODO) ════"
echo "  fin: ${FIN:-NO LLEGÓ (el servidor murió antes de ARNES_FIN)}"
echo "  informe: $(ls -l "$INFORME" 2>/dev/null | awk '{print $5" B"}') · $RESUMEN"
echo "  cargó AethonMod $(grep -o "AethonMod v[0-9.]*\|AethonMod [0-9.]*" "$LOG" | head -1)"
echo "  excepciones ajenas a la sonda en el servidor: $EXCEPCIONES"
grep -E "FALLO " "$LOG" | cut -c1-150 | sed 's/^/  /'
# El total del RESUMEN cuenta lo MEDIBLE (BIEN + MAL); las comprobaciones NO
# MEDIBLE (las de GPU, imposibles en el servidor sin ventana) van aparte.
VERDE=1
[ -n "$FIN" ] || VERDE=0
[ -n "$RESUMEN" ] || VERDE=0
[ "${MAL:-1}" = "0" ] || VERDE=0
[ "$(( ${BIEN:-0} + ${MAL:-0} ))" = "${TOTAL:-0}" ] || VERDE=0
echo "$RESUMEN" | grep -q "resultado: VERDE" || VERDE=0
[ "$EXCEPCIONES" = "0" ] || VERDE=0
if [ "$VERDE" = 1 ]; then echo "  → ARNÉS EN VERDE"; exit 0; fi
echo "  → ARNÉS EN ROJO"; grep -n "FALLO\|Exception" "$LOG" | cut -c1-200 | head -20; exit 1
