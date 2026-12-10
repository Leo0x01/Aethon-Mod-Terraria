#!/usr/bin/env bash
# bancos_final_v6218.sh — v6.218 — EL RESUMEN FINAL Y COHERENTE DE LOS SEIS BANCOS.
#   Repite los dos bancos de la auditoría (guardado, red) contra el .tmod instalado
#   y resume los seis desde sus informes, con el md5 de la compilación en la primera
#   línea. El resumen anterior mezclaba una corrida intermedia del banco «red».
#   Nunca correrlo a la vez que una compilación del mod.
set -u
cd /home/z/my-project
TMOD=$HOME/.local/share/Terraria/tModLoader/Mods/AethonMod.tmod
resumen() {
  local n=$1
  grep -E "VIOLACIONES DEL LOTE|NaN=|registro de la casa" "arnes/salida/${n}_informe.txt" 2>/dev/null | sed "s/^/[bancos] $n · /"
  echo "[bancos] $n · líneas BIEN: $(grep -c "BIEN" "arnes/salida/${n}_informe.txt" 2>/dev/null) · excepciones en el log del servidor: $(grep -c "Exception" "arnes/salida/${n}_servidor.log" 2>/dev/null)"
}
lanza() {
  local nombre=$1 modo=$2 segundos=$3 ataques=${4:-}
  echo "[bancos] $nombre · modo=$modo · ${segundos}s · $(date +%H:%M:%S)"
  bash scripts/arnes_v6210.sh "$nombre" "$modo" "$segundos" "$ataques" > "logs/${nombre}_arnes.log" 2>&1
  echo "[bancos] $nombre · rc=$? · $(grep -c "FIN rc=" "logs/${nombre}_arnes.log") cierre del lanzador"
  resumen "$nombre"
}
{
  echo "[bancos] build: $(stat -c%s "$TMOD") B · md5 $(md5sum "$TMOD" | cut -d' ' -f1) · $(date '+%Y-%m-%d %H:%M:%S')"
  lanza v6218_guardado guardado 30
  lanza v6218_red red 30
  for b in vacio mbanco rc2 montura; do resumen "v6218_$b"; done
  echo "[bancos] FIN · $(date '+%Y-%m-%d %H:%M:%S')"
} > logs/bancos_v6218.log 2>&1
cat logs/bancos_v6218.log
