#!/usr/bin/env bash
# arnes_v6210.sh — v6.210 — EL ARNÉS DE SIMULACIÓN contra el .tmod recién construido.
#
#   bash /home/z/my-project/scripts/arnes_v6210.sh [nombre] [modo] [segundos] [lista_de_ataques]
#
# El arnés (AethonArnes) corre DENTRO de un servidor dedicado de tModLoader con
# AethonMod cargado: pelea contra Aethon Sellado con un muñeco, mide las leyes
# (velocidad 17,5 px/t · tope de 10 sombras · piedad por solape), fuerza las
# fases y la muerte, cuenta excepciones y — nuevo en v6.210 — puede FORZAR la
# lista de ataques (ARNES_ATAQUE) para recorrer LA TRAMPA ESPIRAL (8), EL FILO
# QUE PERSIGUE (19) y LA SENTENCIA RC2 (20) uno a uno.
#   bash scripts/arnes_v6210.sh v6210_trampa ai 100 "8;19;20"
# (La bolsa de las armas de la SForja MURIÓ con las armas: ya no se comprueba.)
set -u
NOMBRE=${1:-v6210_ia}
MODO=${2:-ai}
SEGUNDOS=${3:-70}
ATAQUES=${4:-}
RAIZ=/home/z/my-project
ARNES=$RAIZ/arnes/AethonArnes
SALIDA=$RAIZ/arnes/salida
MODS=$HOME/.local/share/Terraria/tModLoader/Mods
WORLDS=$HOME/.local/share/Terraria/tModLoader/Worlds
LOG=/tmp/arnes_server_v6210.log
mkdir -p "$SALIDA" "$MODS" "$WORLDS" /tmp/xdg && chmod 700 /tmp/xdg
export XDG_RUNTIME_DIR=/tmp/xdg
export DOTNET_ROOT=/tmp/sdk PATH=/tmp/sdk:$PATH
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

if [ ! -f "$MODS/AethonMod.tmod" ]; then echo "ARNÉS: falta $MODS/AethonMod.tmod (corre antes tools/build_v6210.sh)"; exit 2; fi
pkill -9 -f "tModLoader.dll -server" 2>/dev/null; pkill -9 -f "tModLoader.dll -build" 2>/dev/null; sleep 1

# ── 1) compilar el arnés contra el AethonMod.tmod nuevo ─────────────
echo "[arnés] compilando el arnés contra AethonMod.tmod ($(md5sum "$MODS/AethonMod.tmod" | cut -c1-12))…"
ANTES=$(stat -c "%Y %s" "$MODS/AethonArnes.tmod" 2>/dev/null || echo "0 0")
rm -f "$MODS/AethonArnes.tmod"
: > /tmp/tml/tModLoader-Logs/Natives.log 2>/dev/null
( cd /tmp/tml && setsid nohup bash start-tModLoader.sh -build "$ARNES" > /tmp/arnes_build_v6210.log 2>&1 < /dev/null & )
LISTO=0
for i in $(seq 1 84); do   # hasta 7 min
  sleep 5
  if [ -f "$MODS/AethonArnes.tmod" ] && grep -q "Compilation finished" /tmp/arnes_build_v6210.log 2>/dev/null; then
    sleep 3; LISTO=1; break
  fi
  if grep -q -E "error CS|Build failed|failed with" /tmp/arnes_build_v6210.log /tmp/tml/tModLoader-Logs/Natives.log 2>/dev/null; then break; fi
done
pkill -9 -f "tModLoader.dll -build" 2>/dev/null; pkill -9 -f "AethonArnes.csproj" 2>/dev/null; sleep 1
if [ "$LISTO" != 1 ] || [ ! -f "$MODS/AethonArnes.tmod" ]; then
  echo "[arnés] el arnés NO compiló:"; grep -h -E "error CS|Build failed|failed" /tmp/arnes_build_v6210.log /tmp/tml/tModLoader-Logs/Natives.log 2>/dev/null | sort -u | head -20
  exit 2
fi
grep -E "Compilation finished" /tmp/arnes_build_v6210.log | tail -1 | sed 's/^/[arnés] /'

# ── 2) el servidor con los dos mods ─────────────────────────────────
printf '[ "AethonMod", "AethonArnes" ]' > "$MODS/enabled.json"
rm -f "$LOG" /tmp/arnes_salida_v6210.txt
# v6.215 — EL BANCO COMPARA ESCOBA CONTRA MONTURA TICK A TICK: el mundo
# generado al vuelo traía SEMILLA ALEATORIA (spawn y colisiones sub-píxel
# distintos en cada corrida → las trazas divergían por el MUNDO, no por la
# montura). Con -seed fijo el modo banco corre SIEMPRE en el mismo mundo.
SEMILLA=""
if [ "$MODO" = "banco" ]; then
  SEMILLA="-seed 62150612"
  rm -f "$WORLDS/Banco.wld" "$WORLDS/Banco.twld"   # sin mundo viejo: nace limpio con la semilla
fi
( cd /tmp/tml && ARNES_MODO="$MODO" ARNES_NOMBRE="$NOMBRE" ARNES_SEGUNDOS="$SEGUNDOS" ARNES_FASE2_SEG=25 ARNES_FASE3_SEG=45 \
    ARNES_CADA=30 ARNES_RAIZ_MOD=/home/z/my-project/mod/Aethon-Mod-Terraria/AethonMod \
    ARNES_ATAQUE="$ATAQUES" \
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
echo
echo "════ EL VEREDICTO DEL ARNÉS ($NOMBRE · modo $MODO) ════"
echo "  fin: ${FIN:-NO LLEGÓ (el servidor murió antes de ARNES_FIN)}"
echo "  informe: $(ls -l "$SALIDA/${NOMBRE}_informe.txt" 2>/dev/null | awk '{print $5" B"}')"
echo "  cargó AethonMod $(grep -o "AethonMod v[0-9.]*\|AethonMod [0-9.]*" "$LOG" | head -1)"
echo "  excepciones en el servidor: $(grep -c "Exception" "$LOG")"
grep -E "NaN=|VIOLACIONES DEL LOTE|registro de la casa|LEY DE DISTANCIA|ATAQUE FORZADO" "$SALIDA/${NOMBRE}_informe.txt" 2>/dev/null | cut -c1-150 | sed 's/^/  /'
grep -E "FALLO " "$LOG" | cut -c1-150 | sed 's/^/  /'
VERDE=1
[ -n "$FIN" ] || VERDE=0
if [ "$MODO" = "banco" ]; then
  # modo banco: la montura NO pelea — se pide la traza completa y CERO excepciones
  grep -q "la traza (un renglón por tick" "$SALIDA/${NOMBRE}_informe.txt" 2>/dev/null || VERDE=0
  grep -q "fase 18" "$SALIDA/${NOMBRE}_informe.txt" 2>/dev/null || VERDE=0
else
  grep -q "NaN=0" "$SALIDA/${NOMBRE}_informe.txt" 2>/dev/null || VERDE=0
  grep -q "VIOLACIONES DEL LOTE: 0" "$SALIDA/${NOMBRE}_informe.txt" 2>/dev/null || VERDE=0
  grep -q "registro de la casa: FALLOS=0" "$SALIDA/${NOMBRE}_informe.txt" 2>/dev/null || VERDE=0
fi
[ "$(grep -c "Exception" "$LOG")" = "0" ] || VERDE=0
if [ "$VERDE" = 1 ]; then echo "  → ARNÉS EN VERDE"; exit 0; fi
echo "  → ARNÉS EN ROJO"; grep -n "FALLO\|Exception" "$LOG" | cut -c1-200 | head -20; exit 1
