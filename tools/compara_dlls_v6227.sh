#!/usr/bin/env bash
# compara_dlls_v6227.sh — descompila dos builds del mod (p. ej. el DLL que iba
# dentro de un .tmod y el de una compilación nueva) y deja el texto C# de cada
# uno en una carpeta, listo para comparar con diff.
#
#   bash tools/compara_dlls_v6227.sh <dll viejo> <dll nuevo> <carpeta de salida>
#
# Se apoya en el .pdb que lleve cada DLL al lado (nombres de variables
# originales) y en tModLoader (/tmp/tml) para resolver los tipos del juego.
set -eu
VIEJO=$1; NUEVO=$2; SALIDA=$3
ILSPY=${ILSPY:-/home/z/my-project/.work/tools/ilspycmd}
export DOTNET_ROOT=${DOTNET_ROOT:-/tmp/sdk}
export PATH="$DOTNET_ROOT:$PATH" DOTNET_ROLL_FORWARD=LatestMajor
rm -rf "$SALIDA"; mkdir -p "$SALIDA/viejo" "$SALIDA/nuevo"
for LADO in viejo nuevo; do
  case "$LADO" in viejo) DLL=$VIEJO ;; nuevo) DLL=$NUEVO ;; esac
  cp "$DLL" "$SALIDA/$LADO/AethonMod.dll"
  [ -f "${DLL%.dll}.pdb" ] && cp "${DLL%.dll}.pdb" "$SALIDA/$LADO/AethonMod.pdb"
  OP=""; [ -f "$SALIDA/$LADO/AethonMod.pdb" ] && OP=-usepdb
  "$ILSPY" --disable-updatecheck $OP -r /tmp/tml -o "$SALIDA/$LADO" "$SALIDA/$LADO/AethonMod.dll"
done
echo "[compara] $(wc -l < "$SALIDA/viejo/AethonMod.decompiled.cs") líneas viejo · $(wc -l < "$SALIDA/nuevo/AethonMod.decompiled.cs") líneas nuevo"
echo "[compara] diff -u $SALIDA/viejo/AethonMod.decompiled.cs $SALIDA/nuevo/AethonMod.decompiled.cs"
