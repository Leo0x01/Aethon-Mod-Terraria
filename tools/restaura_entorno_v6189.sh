#!/usr/bin/env bash
# restaura_entorno_v6189.sh — LA REANIMACIÓN del entorno (v6.189).
# El recicle del sandbox se llevó /tmp/tml, /tmp/sdk, el respaldo sdk.tar.gz y
# los scripts del workspace. Esta copia vive EN EL REPO (tools/) para que la
# próxima reanimación sea un solo comando desde el clon fresco.
#   bash tools/restaura_entorno_v6189.sh
# Deja: /tmp/sdk (dotnet 8.0.404) · /tmp/tml (tModLoader 2026.09.3.1) ·
#       ~/.local/share/Terraria/tModLoader/Mods/enabled.json · hjson en python.
set -u
SDK_MD5=ff27aff23e06e596a3e1dff73870061f
SDK_URL=https://builds.dotnet.microsoft.com/dotnet/Sdk/8.0.404/dotnet-sdk-8.0.404-linux-x64.tar.gz
TML_URL=https://github.com/tModLoader/tModLoader/releases/download/v2026.09.3.1/tModLoader.zip
mkdir -p /tmp/_dl

if [ -x /tmp/sdk/dotnet ]; then
  echo "[sdk] ya vive: $(/tmp/sdk/dotnet --version)"
else
  echo "[sdk] descargando 8.0.404…"
  curl -sL --retry 3 -o /tmp/_dl/sdk.tar.gz "$SDK_URL" || { echo "FALLO la descarga del SDK"; exit 1; }
  M=$(md5sum /tmp/_dl/sdk.tar.gz | cut -d' ' -f1)
  [ "$M" = "$SDK_MD5" ] || { echo "SDK md5 distinto: $M (esperado $SDK_MD5)"; exit 1; }
  echo "[sdk] md5 OK — extrayendo…"
  mkdir -p /tmp/sdk && tar -xzf /tmp/_dl/sdk.tar.gz -C /tmp/sdk || { echo "FALLO tar del SDK"; exit 1; }
  /tmp/sdk/dotnet --version
fi

if [ -f /tmp/tml/start-tModLoader.sh ]; then
  echo "[tml] ya vive"
else
  echo "[tml] descargando tModLoader 2026.09.3.1…"
  curl -sL --retry 3 -o /tmp/_dl/tml.zip "$TML_URL" || { echo "FALLO la descarga de tML"; exit 1; }
  ls -la /tmp/_dl/tml.zip
  mkdir -p /tmp/tml && (cd /tmp/tml && python3 -I -c "import zipfile,sys; zipfile.ZipFile('/tmp/_dl/tml.zip').extractall('.')" ) || { echo "FALLO unzip de tML"; exit 1; }
  chmod +x /tmp/tml/*.sh 2>/dev/null
  ls /tmp/tml | head -20
fi

MODS=$HOME/.local/share/Terraria/tModLoader/Mods
mkdir -p "$MODS" "$HOME/.local/share/Terraria/tModLoader/Worlds"
echo '["AethonMod"]' > "$MODS/enabled.json"
echo "[mods] enabled.json ✔"

python3 -m pip install --quiet hjson numpy scipy pillow 2>&1 | tail -2
python3 -I -c "import hjson, numpy, scipy, PIL; print('[py] hjson', hjson.__version__, '· numpy', numpy.__version__, '· scipy', scipy.__version__, '· PIL', PIL.__version__)" || { echo "FALLO pip"; exit 1; }

echo "[entorno] LISTO — sdk $(/tmp/sdk/dotnet --version) · tml $(ls /tmp/tml/LaunchLogs 2>/dev/null | head -1; ls /tmp/tml/tModLoader.dll)"
