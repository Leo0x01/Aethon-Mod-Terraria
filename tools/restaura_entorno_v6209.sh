#!/usr/bin/env bash
# restaura_entorno_v6209.sh — LA RESTAURACIÓN DEL SANDBOX (reescrita v6.209).
# La receta de siempre (la del log restaura_entorno_v6189.log de la sesión 41):
#   · SDK dotnet 8.0.404 → /tmp/sdk
#   · tModLoader 2026.09.3.1 → /tmp/tml   (el release es público: sin PAT)
#   · enabled.json del mod · python: hjson numpy scipy PIL
# (El arnés_v6201.sh y el restaura_v6189.sh de antes se perdieron con el
#  recycle del 6-dic: este archivo y arnes_v6209.sh son sus reemplazos.)
set -uo pipefail
mkdir -p /tmp/_dl /tmp/sdk /tmp/tml

if [ -x /tmp/sdk/dotnet ] && [ "$(/tmp/sdk/dotnet --version 2>/dev/null)" = "8.0.404" ]; then
  echo "[sdk] ya está: $(/tmp/sdk/dotnet --version)"
else
  echo "[sdk] descargando 8.0.404…"
  curl -sL --max-time 500 -o /tmp/_dl/sdk.tar.gz \
    "https://builds.dotnet.microsoft.com/dotnet/Sdk/8.0.404/dotnet-sdk-8.0.404-linux-x64.tar.gz" \
    || curl -sL --max-time 500 -o /tmp/_dl/sdk.tar.gz \
    "https://download.visualstudio.microsoft.com/download/pr/dotnet-sdk-8.0.404-linux-x64.tar.gz"
  ls -la /tmp/_dl/sdk.tar.gz
  tar -xzf /tmp/_dl/sdk.tar.gz -C /tmp/sdk && echo "[sdk] $(/tmp/sdk/dotnet --version)"
fi

if [ -f /tmp/tml/tModLoader.dll ]; then
  echo "[tml] ya está: $(ls -la /tmp/tml/tModLoader.dll | awk '{print $5}') B"
else
  echo "[tml] descargando tModLoader 2026.09.3.1…"
  curl -sL --max-time 500 -o /tmp/_dl/tml.zip \
    "https://github.com/tModLoader/tModLoader/releases/download/v2026.09.3.1/tModLoader.zip"
  ls -la /tmp/_dl/tml.zip
  # v6.191 — el zip debe existir y medir más de 10 MB antes de descomprimir
  if [ -s /tmp/_dl/tml.zip ] && [ "$(stat -c %s /tmp/_dl/tml.zip)" -gt 10000000 ]; then
    (cd /tmp/tml && unzip -qo /tmp/_dl/tml.zip) && ls /tmp/tml/tModLoader.dll >/dev/null \
      && echo "[tml] /tmp/tml/tModLoader.dll OK"
  else
    echo "[tml] FALLÓ la descarga ($(stat -c %s /tmp/_dl/tml.zip 2>/dev/null || echo 0) bytes)"
    exit 1
  fi
fi

mkdir -p ~/.local/share/Terraria/tModLoader/Mods ~/.local/share/Terraria/tModLoader/Worlds
echo '[ "AethonMod" ]' > ~/.local/share/Terraria/tModLoader/Mods/enabled.json
echo "[mods] enabled.json ✔"

python3 -c "import hjson, numpy, scipy, PIL" 2>/dev/null && echo "[py] ya están" || {
  pip install --quiet hjson numpy scipy pillow 2>&1 | tail -1
}
python3 -c "import hjson, numpy, scipy, PIL; print('[py] numpy', numpy.__version__, '· scipy', scipy.__version__, '· PIL', PIL.__version__)"

echo "[entorno] LISTO — sdk 8.0.404 · tml /tmp/tml/tModLoader.dll"
exit 0
