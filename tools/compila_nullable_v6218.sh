#!/usr/bin/env bash
# compila_nullable_v6218.sh — v6.218 — LA COMPILACIÓN DE LA AUDITORÍA.
#   Compila el mod en una copia FUERA del repo (en /tmp) con el contexto de
#   nulabilidad encendido (avisos CS86xx: "posible valor nulo") y los
#   analizadores de Roslyn que detectan errores de lógica. El build de verdad
#   (tModLoader -build) compila con <Nullable>disable</Nullable> y por eso no
#   avisa de nada de esto. No toca el repo ni el .tmod instalado.
#   Uso: bash scripts/compila_nullable_v6218.sh
set -uo pipefail
REPO=/home/z/my-project/mod/Aethon-Mod-Terraria
TRABAJO=/tmp/audit_v6218
SRC=$TRABAJO/src
SALIDA=/home/z/my-project/logs/auditoria_nullable_v6218.txt
DOTNET=/tmp/sdk/dotnet
[ -x "$DOTNET" ] || { echo "[auditoría] FALLA: falta el SDK (corre scripts/restaura_entorno_v6209.sh)"; exit 1; }
[ -f /tmp/tml/tModLoader.dll ] || { echo "[auditoría] FALLA: falta tModLoader en /tmp/tml"; exit 1; }

rm -rf "$TRABAJO" && mkdir -p "$SRC"
( cd "$REPO/AethonMod" && find . -name "*.cs" -not -path "./obj/*" -not -path "./bin/*" -print0 | while IFS= read -r -d '' f; do
    mkdir -p "$SRC/$(dirname "$f")" && cp "$f" "$SRC/$f"
  done )

cat > "$SRC/AethonAudit.csproj" <<'XML'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <LangVersion>latest</LangVersion>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    <AssemblyName>AethonMod</AssemblyName>
    <RootNamespace>AethonMod</RootNamespace>
    <EnableNETAnalyzers>true</EnableNETAnalyzers>
    <AnalysisLevel>latest</AnalysisLevel>
    <AnalysisMode>All</AnalysisMode>
    <EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
    <WarningLevel>4</WarningLevel>
    <TreatWarningsAsErrors>false</TreatWarningsAsErrors>
    <GenerateAssemblyInfo>false</GenerateAssemblyInfo>
    <NoWarn>$(NoWarn);NETSDK1206;CA1416;CS1591;CA2255</NoWarn>
    <IntermediateOutputPath>/tmp/audit_v6218/obj/</IntermediateOutputPath>
    <OutputPath>/tmp/audit_v6218/bin/</OutputPath>
  </PropertyGroup>
  <ItemGroup>
    <Reference Include="tModLoader"><HintPath>/tmp/tml/tModLoader.dll</HintPath><Private>false</Private></Reference>
    <Reference Include="FNA"><HintPath>/tmp/tml/Libraries/FNA/1.0.0/FNA.dll</HintPath><Private>false</Private></Reference>
    <Reference Include="ReLogic"><HintPath>/tmp/tml/Libraries/ReLogic/1.0.0/ReLogic.dll</HintPath><Private>false</Private></Reference>
    <Reference Include="TerrariaHooks"><HintPath>/tmp/tml/Libraries/TerrariaHooks/0.0.0.0/TerrariaHooks.dll</HintPath><Private>false</Private></Reference>
    <Reference Include="Newtonsoft.Json"><HintPath>/tmp/tml/Libraries/newtonsoft.json/13.0.3/lib/net6.0/Newtonsoft.Json.dll</HintPath><Private>false</Private></Reference>
    <Reference Include="log4net"><HintPath>/tmp/tml/Libraries/log4net/2.0.8.0/log4net.dll</HintPath><Private>false</Private></Reference>
  </ItemGroup>
  <ItemGroup>
    <None Include=".globalconfig" />
  </ItemGroup>
</Project>
XML

# Solo las reglas que señalan errores de verdad; el resto (estilo, nombres,
# globalización, rendimiento) se apaga para que el aviso útil no se ahogue.
cat > "$SRC/.globalconfig" <<'CONF'
is_global = true

dotnet_analyzer_diagnostic.category-Style.severity = none
dotnet_analyzer_diagnostic.category-Naming.severity = none
dotnet_analyzer_diagnostic.category-Documentation.severity = none
dotnet_analyzer_diagnostic.category-Globalization.severity = none
dotnet_analyzer_diagnostic.category-Interoperability.severity = none
dotnet_analyzer_diagnostic.category-Performance.severity = none
dotnet_analyzer_diagnostic.category-Maintainability.severity = none
dotnet_analyzer_diagnostic.category-Design.severity = none
dotnet_analyzer_diagnostic.category-Usage.severity = none
dotnet_analyzer_diagnostic.category-Security.severity = none
dotnet_analyzer_diagnostic.category-Reliability.severity = none

# condiciones que nunca cambian (lógica muerta)
dotnet_diagnostic.CA1508.severity = warning
# ReferenceEquals con tipos de valor: siempre falso
dotnet_diagnostic.CA2013.severity = warning
# Cast/OfType con tipos incompatibles: siempre vacío
dotnet_diagnostic.CA2021.severity = warning
# asignar a un símbolo y a su miembro en la misma instrucción
dotnet_diagnostic.CA2246.severity = warning
# argumentos de string.Format que no casan con la plantilla
dotnet_diagnostic.CA2241.severity = warning
# resultado de un método ignorado
dotnet_diagnostic.CA1806.severity = warning
# stackalloc dentro de un bucle
dotnet_diagnostic.CA2014.severity = warning
# Buffer.BlockCopy con argumentos que no casan
dotnet_diagnostic.CA2018.severity = warning
# ValueTask mal usado
dotnet_diagnostic.CA2012.severity = warning
# finalizador vacío
dotnet_diagnostic.CA1821.severity = warning
# excepciones en sitios inesperados (propiedades, operadores, getters)
dotnet_diagnostic.CA1065.severity = warning
# variables locales a las que se asigna y nunca se lee (lógica olvidada)
dotnet_diagnostic.IDE0059.severity = warning
CONF

cd "$SRC" || exit 1
echo "# compilación de la auditoría v6.218 · $(date '+%F %T') · fuente: $REPO/AethonMod" > "$SALIDA"
"$DOTNET" build -nologo -v:q -clp:NoSummary -p:UseSharedCompilation=false 2>&1 | sed "s#$SRC/##g" >> "$SALIDA"
echo "# fin: $(date '+%F %T')" >> "$SALIDA"
echo "[auditoría]avisos: $(grep -c 'warning' "$SALIDA") · errores: $(grep -c ' error ' "$SALIDA") · detalle: $SALIDA"
