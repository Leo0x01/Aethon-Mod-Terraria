#!/usr/bin/env python3
"""patch_arnes_v6217.py — engancha los bancos de la v6.217 (V6217.cs) al arnés."""
import pathlib
import re
import sys

RAIZ = pathlib.Path("/home/z/my-project")
SISTEMA = RAIZ / "arnes/AethonArnes/Sistema.cs"
NUEVO = RAIZ / "arnes/AethonArnes/V6217.cs"
LANZADOR = RAIZ / "scripts/arnes_v6210.sh"

texto = SISTEMA.read_text(encoding="utf-8")
original = texto


def cambia(viejo, nuevo):
    global texto
    n = texto.count(viejo)
    if n != 1:
        if nuevo in texto:
            print("ya aplicado:", viejo[:50].replace("\n", " "))
            return
        print("FALLA: %d coincidencias de %r" % (n, viejo[:70]))
        sys.exit(1)
    texto = texto.replace(viejo, nuevo)


cambia("    public class ArnesSistema : ModSystem\n",
       "    public partial class ArnesSistema : ModSystem\n")
cambia("                if (_tick < 30) return;\n                Preparar();\n",
       "                if (_tick < 30) return;\n                ReiniciarV6217();   // v6.217\n                Preparar();\n")
cambia('            if (_modo == "banco") { PasoBanco(); return; }\n',
       '            if (_modo == "banco") { PasoBanco(); return; }\n'
       '            if (_modo == "mbanco") { PasoMBanco(); return; }   // v6.217\n'
       '            if (_modo == "vacio") { PasoVacio(); return; }     // v6.217\n')
cambia("            // EL JEFE: nace 300 px sobre el punto de aparición en estado NACER (lo\n",
       "            if (_modo == \"vacio\" || _modo == \"mbanco\") { PrepararSinJefeV6217(); return; }   // v6.217\n"
       "            InstalarContadorRC2();   // v6.217: cada RC2 que nace queda anotado\n"
       "            // EL JEFE: nace 300 px sobre el punto de aparición en estado NACER (lo\n")
cambia("            _centroMuñecoDuranteIA = Main.player[0].Center;\n            Muñeco();\n",
       "            _centroMuñecoDuranteIA = Main.player[0].Center;\n            Muñeco();\n"
       "            if (_modo == \"montura\") RelojDelCliente(Main.player[0]);   // v6.217: el reloj del cliente\n"
       "            SeguirRC2(_idxJefe >= 0 && _idxJefe < Main.maxNPCs ? Main.npc[_idxJefe] : null);   // v6.217: un RC2 por activación\n")
cambia('if (_modo == "montura" && _tick >= 60 && _tick % 60 == 0) SondaMontura();',
       'if (_modo == "montura" && _tick >= 60 && _tick % 60 == 0 && _tick < _desmontarEn) SondaMontura();')

# EL BLOQUE (7) de SondaMontura: el dash ya no es un estado que dura para siempre
ini = texto.index("                p.statMana -= 200;\n                global::AethonMod.Content.Mounts.AndarEstelarMount.VueloDash = true;\n")
fin_marca = '"el rumbo del dash no quedó fijado (DashRumbo=" + global::AethonMod.Content.Mounts.AndarEstelarMount.DashRumbo + ")");\n'
fin = texto.index(fin_marca, ini) + len(fin_marca)
if "SondaDashV6217(p);" in texto[ini:fin]:
    print("ya aplicado: el bloque del dash")
else:
    texto = texto[:ini] + "                SondaDashV6217(p);   // v6.217: una sola vez, rumbo Vector2, se apaga sola\n" + texto[fin:]

if texto != original:
    SISTEMA.write_text(texto, encoding="utf-8")
    print("Sistema.cs parcheado")
else:
    print("Sistema.cs ya estaba parcheado")

# EL NUEVO ARCHIVO toma el espacio de nombres del arnés
m = re.search(r"^namespace\s+([\w.]+)", texto, re.M)
if not m:
    print("FALLA: Sistema.cs no declara namespace")
    sys.exit(1)
nuevo = NUEVO.read_text(encoding="utf-8")
if "@@NAMESPACE@@" in nuevo:
    NUEVO.write_text(nuevo.replace("@@NAMESPACE@@", m.group(1)), encoding="utf-8")
print("V6217.cs en el namespace", m.group(1))

# EL LANZADOR: ¿compila por lista de archivos? entonces hay que añadir V6217.cs
l = LANZADOR.read_text(encoding="utf-8")
lineas = l.split("\n")
cambiado = 0
for i, linea in enumerate(lineas):
    if "Sistema.cs" in linea and "V6217.cs" not in linea and ("csc" in linea or "dotnet" in linea or ".cs" in linea):
        lineas[i] = linea.replace("Sistema.cs", "Sistema.cs V6217.cs")
        cambiado += 1
        print("lanzador:", lineas[i].strip()[:160])
if cambiado:
    LANZADOR.write_text("\n".join(lineas), encoding="utf-8")
print("lanzador: %d líneas tocadas · menciona V6217.cs: %s · lista explícita: %s" % (
    cambiado, "V6217" in l, bool(re.search(r"Sistema\.cs", l))))
for cs in (RAIZ / "arnes/AethonArnes").glob("*.csproj"):
    c = cs.read_text(encoding="utf-8")
    if "V6217.cs" not in c and "Sistema.cs" in c:
        c = re.sub(r'(<Compile Include=")Sistema\.cs"', r'\1V6217.cs" />\n    \1Sistema.cs"', c, count=1)
        cs.write_text(c, encoding="utf-8")
        print("csproj parcheado:", cs.name)
