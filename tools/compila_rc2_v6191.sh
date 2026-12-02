#!/usr/bin/env bash
# compila_rc2_v6191.sh — LA CADENA DE COMPILACIÓN DEL HAZ CONCENTRADO (v6.191)
# La receta de EFECTOS-Y-LIBRERIAS.md §1.3 con los nombres reales de la CLI
# de vkd3d-shader 2.1 (scripts/restaura_vkd3d_v6191.sh repone el compilador):
#   1) vkd3d-compiler  .fx → ps.bin + vs.bin (bytecode SM3 d3dbc con CTAB)
#   2) fx20_build.py   el binario de efecto fx_2_0 (layout fxc exacto)
#   3) fx20_validate.py  MOJOSHADER_compileEffect REAL de libFNA3D + BeginPass
#   4) forense_fxc_v6191.py  los literales del binario (la envolvente y la
#      rejilla que el juego carga DE VERDAD)
set -euo pipefail
export LD_LIBRARY_PATH=/tmp/vkd3d21/root/usr/lib/x86_64-linux-gnu
VK=/tmp/vkd3d21/root/usr/bin/vkd3d-compiler
cd /home/z/my-project/mod
FX=AethonMod/Content/Effects/Shaders/HazConcentradoShader.fx
OUT=AethonMod/Content/Effects/Shaders/HazConcentradoShader.fxc
mkdir -p /tmp/rc2
"$VK" -b d3dbc -p ps_3_0 -e PixelShaderFunction "$FX" -o /tmp/rc2/ps.bin
"$VK" -b d3dbc -p vs_3_0 -e VertexShaderFunction "$FX" -o /tmp/rc2/vs.bin
ls -la /tmp/rc2/ps.bin /tmp/rc2/vs.bin
python3 tools/fx20_build.py --fx "$FX" --vs /tmp/rc2/vs.bin --ps /tmp/rc2/ps.bin --out "$OUT"
python3 tools/fx20_validate.py "$OUT"
python3 tools/forense_fxc_v6191.py "$OUT"
