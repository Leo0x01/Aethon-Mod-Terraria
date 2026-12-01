#!/usr/bin/env bash
# genera_oraculo_v6189.sh — EL ORÁCULO de la casa (v6.189).
# Escribe /home/z/.verify/verify.csproj (EnableDefaultCompileItems=false +
# <Compile Include> recursivo de TODO el árbol del mod + las referencias del
# tML real, net8.0, NoWarn VACÍO — R9: 0 warnings ES un error) y compila.
# Gate: 0 errores / 0 avisos. Más estricto que el -build de tML.
#   bash tools/genera_oraculo_v6189.sh            (compila)
#   bash tools/genera_oraculo_v6189.sh --solo-csproj (solo reescribe el csproj)
set -u
MOD=/home/z/my-project/mod/AethonMod
TML=/tmp/tml
OUT="${ORACULO_OUT:-/home/z/.verify}"
mkdir -p "$OUT"
LIB=$TML/Libraries
f() { ls "$LIB"/$1/*/*.dll 2>/dev/null | head -1; }

{
cat <<EOF
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <AssemblyName>verify</AssemblyName>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <TargetFramework>net8.0</TargetFramework>
    <LangVersion>latest</LangVersion>
    <Nullable>disable</Nullable>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    <NoWarn></NoWarn>
    <WarningLevel>4</WarningLevel>
    <GenerateAssemblyInfo>false</GenerateAssemblyInfo>
    <NoStandardLibraries>false</NoStandardLibraries>
    <ImplicitUsings>disable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
EOF
find "$MOD" -name '*.cs' -not -path '*/obj/*' -not -path '*/bin/*' | sort | sed "s#^#    <Compile Include=\"#; s#\$#\" />#"
cat <<EOF
  </ItemGroup>
  <ItemGroup>
    <Reference Include="tModLoader"><HintPath>$TML/tModLoader.dll</HintPath><Private>false</Private></Reference>
    <Reference Include="Terraria"><HintPath>$TML/Terraria.dll</HintPath><Private>false</Private></Reference>
    <Reference Include="FNA"><HintPath>$(f FNA)</HintPath><Private>false</Private></Reference>
    <Reference Include="ReLogic"><HintPath>$(f ReLogic)</HintPath><Private>false</Private></Reference>
    <Reference Include="TerrariaHooks"><HintPath>$(f TerrariaHooks)</HintPath><Private>false</Private></Reference>
    <Reference Include="Steamworks.NET"><HintPath>$(f steamworks.net.anycpu)</HintPath><Private>false</Private></Reference>
    <Reference Include="log4net"><HintPath>$(f log4net)</HintPath><Private>false</Private></Reference>
    <Reference Include="CsvHelper"><HintPath>$(f CsvHelper)</HintPath><Private>false</Private></Reference>
    <Reference Include="MP3Sharp"><HintPath>$(f MP3Sharp)</HintPath><Private>false</Private></Reference>
    <Reference Include="NVorbis"><HintPath>$(f NVorbis)</HintPath><Private>false</Private></Reference>
    <Reference Include="Newtonsoft.Json"><HintPath>$(f newtonsoft.json)</HintPath><Private>false</Private></Reference>
  </ItemGroup>
</Project>
EOF
} > "$OUT/verify.csproj"

echo "[oráculo] csproj: $(grep -c 'Compile Include' "$OUT/verify.csproj") .cs · $(grep -c 'Reference Include' "$OUT/verify.csproj") referencias"
if [ "${1:-}" = "--solo-csproj" ]; then exit 0; fi

cd "$OUT"
rm -rf obj bin
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
/tmp/sdk/dotnet build -nologo -v:q -clp:"NoSummary;NoItemAndPropertyList" verify.csproj > "$OUT/oraculo.log" 2>&1
RC=$?
ERRORES=$(grep -c -E "error CS|error MSB" "$OUT/oraculo.log")
AVISOS=$(grep -c -E "warning CS|warning MSB" "$OUT/oraculo.log")
echo "[oráculo] rc=$RC · errores=$ERRORES · avisos=$AVISOS"
if [ "$ERRORES" != "0" ] || [ "$AVISOS" != "0" ]; then
  grep -E "error CS|warning CS|error MSB|warning MSB" "$OUT/oraculo.log" | sed -E 's#/home/z/my-project/mod/AethonMod/##' | sort -u | head -60
  exit 1
fi
echo "[oráculo] 0 ERRORES / 0 AVISOS ✔"
