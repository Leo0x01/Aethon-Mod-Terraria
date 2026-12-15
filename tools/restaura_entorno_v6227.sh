#!/usr/bin/env bash
# restaura_entorno_v6227.sh — vuelve a crear en /tmp las herramientas de
# compilación (se pierden con cada reciclado del sandbox).
#
#   bash tools/restaura_entorno_v6227.sh
#
# Deja el SDK de .NET 8.0.404 en /tmp/sdk y tModLoader 2026.09.3.1 en /tmp/tml
# (la misma versión con la que se compiló y verificó la v6.227), y prepara la
# carpeta de mods con AethonMod y AethonArnes activados.
set -eu
DL=/tmp/_dl
SDK_VER=8.0.404
TML_VER=v2026.09.3.1
mkdir -p "$DL" /tmp/sdk /tmp/tml /tmp/xdg
chmod 700 /tmp/xdg
if [ ! -x /tmp/sdk/dotnet ]; then
  echo "[sdk] descargando $SDK_VER…"
  curl -fL --retry 3 -sS -o "$DL/sdk.tar.gz" "https://builds.dotnet.microsoft.com/dotnet/Sdk/$SDK_VER/dotnet-sdk-$SDK_VER-linux-x64.tar.gz"
  tar -xzf "$DL/sdk.tar.gz" -C /tmp/sdk
fi
if [ ! -f /tmp/tml/tModLoader.dll ]; then
  echo "[tml] descargando tModLoader $TML_VER…"
  curl -fL --retry 3 -sS -o "$DL/tml.zip" "https://github.com/tModLoader/tModLoader/releases/download/$TML_VER/tModLoader.zip"
  python3 -c 'import sys, zipfile; zipfile.ZipFile(sys.argv[1]).extractall(sys.argv[2])' "$DL/tml.zip" /tmp/tml
fi
chmod +x /tmp/tml/*.sh /tmp/tml/LaunchUtils/*.sh 2>/dev/null || true
MODS=$HOME/.local/share/Terraria/tModLoader/Mods
mkdir -p "$MODS"
printf '[ "AethonMod", "AethonArnes" ]\n' > "$MODS/enabled.json"
echo "[entorno] LISTO · sdk $(/tmp/sdk/dotnet --version) · tml $(stat -c %s /tmp/tml/tModLoader.dll) B · mods $MODS"
