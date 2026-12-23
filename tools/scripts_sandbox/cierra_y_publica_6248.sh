#!/usr/bin/env bash
# cierra_y_publica_6248.sh — espera la lista de quince bancos y, si cierra en verde, cierra y publica la v6.248.
# Uso: bash cierra_y_publica_6248.sh [segundos máximos de espera, por defecto 540]
cd /home/z/my-project/Aethon-Mod-Terraria || exit 1
RESUMEN=/home/z/my-project/arnes/salida/bancos_finales_v6248.txt
LIMITE=${1:-540}
t=0
while [ $t -lt $LIMITE ]; do
  grep -q "LISTO" "$RESUMEN" 2>/dev/null && break
  sleep 30; t=$((t+30))
done
echo "bancos cerrados: $(grep -c RESUMEN "$RESUMEN" 2>/dev/null)/15 · esperados ${t}s"
grep "RESUMEN" "$RESUMEN" 2>/dev/null | awk '{print $1, $(NF)}' | tr '\n' ';'; echo
if ! grep -q "LISTO" "$RESUMEN" 2>/dev/null; then echo "AUN NO TERMINA"; exit 0; fi
if ! grep -q "bancos en rojo: 0" "$RESUMEN"; then
  echo "LISTA EN ROJO: NO SE PUBLICA"
  grep -n "resultado: ROJO" "$RESUMEN" | head -5
  exit 0
fi
python3 /home/z/my-project/scripts/cierra_v6248.py || { echo "CIERRA FALLO"; exit 3; }
mkdir -p /home/z/my-project/.work
git add -A
git commit -q -m "v6.248 — la burla del grimorio ante la muerte (una de cada diez muertes con el libro a la mano, por la voz del grimorio y nunca por chat) y el libro de la llegada nace centrado sobre el altar que ya estaba; lista de quince bancos en verde, notas, cambios e informe de continuación" || true
bash /home/z/my-project/scripts/git_con_token.sh push -q origin wip/v6.240 || { echo "PUSH FALLO"; exit 4; }
GITHUB_TOKEN="$(cat /home/z/my-project/.github_token)" bash tools/publica_github.sh 6.248 notas_v6.248.md > /home/z/my-project/.work/publica_6.248.log 2>&1
echo "publica rc=$?"
tail -6 /home/z/my-project/.work/publica_6.248.log
md5sum /home/z/my-project/download/AethonMod_v6.248.tmod 2>/dev/null
