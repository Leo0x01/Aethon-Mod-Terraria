#!/usr/bin/env bash
# compara_dlls_v6227.sh — v6.227 — compara dos builds del mod por su código:
# descompila los dos DLL (p. ej. el que iba dentro de un .tmod y el de una
# compilación nueva) tipo a tipo y lista las diferencias de verdad.
#
#   bash tools/compara_dlls_v6227.sh <dll viejo> <dll nuevo> <carpeta de salida>
#
# Descompila con ILSpy (ilspycmd) en modo proyecto — un archivo por tipo —
# con el .pdb que lleve cada DLL al lado (nombres de variables originales) y
# tModLoader (/tmp/tml) como referencia. El descompilador no siempre escribe
# los miembros de un tipo en el mismo orden, así que los archivos que solo se
# diferencian en el orden se dan por iguales: se compara también línea a línea
# con las líneas ordenadas.
#
# Sale con 0 si no hay ninguna diferencia real y con 1 si la hay.
set -u
VIEJO=$1; NUEVO=$2; SALIDA=$3
ILSPY=${ILSPY:-/home/z/my-project/.work/tools/ilspycmd}
export DOTNET_ROOT=${DOTNET_ROOT:-/tmp/sdk}
export PATH="$DOTNET_ROOT:$PATH" DOTNET_ROLL_FORWARD=LatestMajor
REFS=$SALIDA/refs
rm -rf "$SALIDA"; mkdir -p "$SALIDA/viejo" "$SALIDA/nuevo" "$REFS"
cp /tmp/tml/tModLoader.dll "$REFS/"
find /tmp/tml/Libraries -maxdepth 2 -name '*.dll' | grep -iE 'FNA|ReLogic|newtonsoft|log4net|hjson|Humanizer|MonoMod\.RuntimeDetour|MonoMod\.Utils' | xargs -I{} cp {} "$REFS/"
for LADO in viejo nuevo; do
  case "$LADO" in viejo) DLL=$VIEJO ;; nuevo) DLL=$NUEVO ;; esac
  mkdir -p "$SALIDA/$LADO/src"
  cp "$DLL" "$SALIDA/$LADO/AethonMod.dll"
  OP=""
  if [ -f "${DLL%.dll}.pdb" ]; then cp "${DLL%.dll}.pdb" "$SALIDA/$LADO/AethonMod.pdb"; OP=-usepdb; fi
  "$ILSPY" --disable-updatecheck $OP -p -r "$REFS" -o "$SALIDA/$LADO/src" "$SALIDA/$LADO/AethonMod.dll"
done
echo "[compara] tipos: viejo $(find "$SALIDA/viejo/src" -name '*.cs' | wc -l) · nuevo $(find "$SALIDA/nuevo/src" -name '*.cs' | wc -l) · DLL $(stat -c %s "$SALIDA/viejo/AethonMod.dll") B → $(stat -c %s "$SALIDA/nuevo/AethonMod.dll") B"
DISTINTOS=0; REALES=0
while IFS= read -r linea; do
  caso=${linea%% *}; resto=${linea#* }
  case "$caso" in
    Files)
      a=$SALIDA/${resto%% and *}; b=$SALIDA/${resto##* and }; b=${b% differ}
      n=$(basename "$a")
      LIMPIA='Unknown result type\|but got Unknown'
      if diff <(grep -v "$LIMPIA" "$a" | sort) <(grep -v "$LIMPIA" "$b" | sort) > /dev/null; then
        echo "[compara] mismo contenido en distinto orden: $n"
      else
        REALES=$((REALES + 1))
        echo "[compara] DIFERENCIA REAL: $n"; diff <(grep -v "$LIMPIA" "$a" | sort) <(grep -v "$LIMPIA" "$b" | sort) | head -30
      fi
      ;;
    Only)
      DISTINTOS=$((DISTINTOS + 1)); echo "[compara] SOLO EN UNO: $linea"
      ;;
  esac
done < <(cd "$SALIDA" && diff -rq viejo/src nuevo/src | grep -v '\.csproj')
echo "[compara] diferencias reales: $REALES · tipos que solo están en un build: $DISTINTOS"
[ "$REALES" = 0 ] && [ "$DISTINTOS" = 0 ]
