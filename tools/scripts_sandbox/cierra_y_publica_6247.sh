#!/usr/bin/env bash
# cierra_y_publica_6247.sh — espera la lista de catorce bancos y, si cierra en verde, cierra y publica la v6.247.
# Uso: bash cierra_y_publica_6247.sh [segundos máximos de espera, por defecto 540]
cd /home/z/my-project/Aethon-Mod-Terraria || exit 1
RESUMEN=/home/z/my-project/arnes/salida/bancos_finales_v6247.txt
LIMITE=${1:-540}
t=0
while [ $t -lt $LIMITE ]; do
  grep -q "LISTO" "$RESUMEN" 2>/dev/null && break
  sleep 30; t=$((t+30))
done
echo "bancos cerrados: $(grep -c RESUMEN "$RESUMEN" 2>/dev/null)/14 · esperados ${t}s"
grep "RESUMEN" "$RESUMEN" 2>/dev/null | awk '{print $1, $(NF)}' | tr '\n' ';'; echo
if ! grep -q "LISTO" "$RESUMEN" 2>/dev/null; then echo "AUN NO TERMINA"; exit 0; fi
if ! grep -q "bancos en rojo: 0" "$RESUMEN"; then
  echo "LISTA EN ROJO: NO SE PUBLICA"
  grep -n "resultado: ROJO" "$RESUMEN" | head -5
  exit 0
fi
python3 /home/z/my-project/scripts/cierra_v6247.py || { echo "CIERRA FALLO"; exit 3; }
git add -A
git commit -q -m "v6.247 — voces del grimorio en los eventos de Terraria y grito de cambio de fase con ondas por todo el mapa; lista de catorce bancos en verde, notas, cambios e informe de continuación" || true
bash /home/z/my-project/scripts/git_con_token.sh push -q origin wip/v6.240 || { echo "PUSH FALLO"; exit 4; }
GITHUB_TOKEN="$(cat /home/z/my-project/.github_token)" bash tools/publica_github.sh 6.247 notas_v6.247.md > /home/z/my-project/.work/publica_6.247.log 2>&1
echo "publica rc=$?"
tail -6 /home/z/my-project/.work/publica_6.247.log
md5sum /home/z/my-project/download/AethonMod_v6.247.tmod 2>/dev/null
