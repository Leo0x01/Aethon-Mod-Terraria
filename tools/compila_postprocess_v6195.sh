#!/usr/bin/env bash
# compila_postprocess_v6195.sh — EL .fxc QUE FALTÓ EN LA v6.194.
#
# El client.log del dueño (2/12/2026 20:19:08):
#   AssetLoadException: Asset could not be found:
#     "Content\Effects\Shaders\PostProcessShader"
# Causa real: build.txt excluye *.fx del paquete y el juego lee el .fxc
# (binario fx_2_0). Los cinco shaders veteranos tienen su .fxc al lado;
# PostProcessShader.fx se entregó SOLO — violó la ley 1 del códice
# (EFECTOS-Y-LIBRERIAS.md §1.4). Este script lo compila con LA MISMA cadena
# de la casa (receta §1.3):
#   1) vkd3d-compiler  .fx → ps.bin (bytecode SM3 d3dbc con CTAB)
#   2) fx20_build.py   el binario de efecto fx_2_0 (--solo-ps: el pase
#      full-screen conserva el vertex shader del SpriteBatch)
#   3) fx20_validate.py MOJOSHADER_compileEffect REAL de libFNA3D + BeginPass
set -euo pipefail
export LD_LIBRARY_PATH=/tmp/vkd3d21/root/usr/lib/x86_64-linux-gnu
VK=/tmp/vkd3d21/root/usr/bin/vkd3d-compiler
cd /home/z/my-project/mod
FX=AethonMod/Content/Effects/Shaders/PostProcessShader.fx
OUT=AethonMod/Content/Effects/Shaders/PostProcessShader.fxc
mkdir -p /tmp/postfx
"$VK" -b d3dbc -p ps_3_0 -e PSMismaCamara "$FX" -o /tmp/postfx/ps.bin
ls -la /tmp/postfx/ps.bin
python3 tools/fx20_build.py --fx "$FX" --solo-ps --ps /tmp/postfx/ps.bin --out "$OUT"
python3 tools/fx20_validate.py "$OUT"
echo "[postfx] listo: $OUT ($(stat -c%s "$OUT") B)"
