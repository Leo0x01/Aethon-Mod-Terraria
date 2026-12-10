#!/usr/bin/env bash
# bancos_v6218.sh — v6.218 — LOS SEIS BANCOS DEL ARNÉS CONTRA EL .tmod DE LA v6.218.
#   Los dos de la auditoría (guardado, red) y los cuatro de la v6.217 repetidos
#   (vacio, mbanco, rc2, montura): seis en total, uno detrás de otro, nunca a la vez.
set -u
cd /home/z/my-project
lanza() {
  local nombre=$1 modo=$2 segundos=$3 ataques=${4:-}
  echo "[bancos] $nombre · modo=$modo · ${segundos}s · ataques='$ataques' · $(date +%H:%M:%S)"
  bash scripts/arnes_v6210.sh "$nombre" "$modo" "$segundos" "$ataques" > "logs/${nombre}_arnes.log" 2>&1
  echo "FIN rc=$?" >> "logs/${nombre}_arnes.log"
  grep -E "VIOLACIONES DEL LOTE|NaN=|registro de la casa" "arnes/salida/${nombre}_informe.txt" 2>/dev/null | sed "s/^/[bancos] $nombre · /"
  echo "[bancos] $nombre · excepciones en el log del servidor: $(grep -c "Exception" "arnes/salida/${nombre}_servidor.log" 2>/dev/null)"
}
lanza v6218_guardado   guardado 30
lanza v6218_red       red     30
lanza v6218_vacio     vacio   14
lanza v6218_mbanco    mbanco  13
lanza v6218_rc2       ai      100 "20"
lanza v6218_montura   montura 100
echo "[bancos] TODOS LOS BANCOS TERMINARON · $(date +%H:%M:%S)"
