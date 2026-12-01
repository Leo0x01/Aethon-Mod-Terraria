#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
sim_dialogos_devorar_v6189.py — EL SIM DE LOS DIÁLOGOS DE DEVORAR (TAREA T2, v6.189).
  1. Parsea los 3 hjson (es-MX / es-ES / en-US) en rutas planas «a.b.c».
  2. Comprueba que los 3 idiomas tienen EL MISMO conjunto de claves bajo Eco.VozJefe
     y bajo Pueblo.Inquietud (R7: hjson simétrico).
  3. Lee las claves de voz que pide el CÓDIGO (EcoSistema.ClaveDeVoz → return "X";
     claves literales «Eco.VozJefe.» en todo el .cs) y exige X1..X3 en los 3 idiomas.
  4. Cobertura: cada jefe devorable de vanilla (boss=true o ShouldBeCountedAsBoss —
     la lista real del Terraria.dll de este tML, sondeada con probe_jefes_v6189)
     debe aparecer en ClaveDeVoz; las PARTES (EsParteDeJefe / brazos) no hablan.
  5. Las claves del MOMENTO DE DEVORAR existen en los 3 idiomas: la frase del
     guardián (flotante) y su aviso de nivel (chat), el Devoramundo, el interior.
  6. El guardián YA NO habla por el chat: en FaucesGlobalNPC.cs la clave
     GuardianDetenido solo viaja por HablarAlPortador (EcoLib).
  7. T6: LoreHabla19 + la sección [19] del libro (40–90 palabras por párrafo),
     UmbralesLore termina en 120, y el mapa de PuebloInquietudNPC (>= 9 vecinos,
     >= 18 líneas) existe en los 3 idiomas.
  python3 tools/sim_dialogos_devorar_v6189.py
"""
import pathlib
import re
import sys

RAIZ = pathlib.Path(__file__).resolve().parent.parent / "AethonMod"
IDIOMAS = ["es-MX", "es-ES", "en-US"]
fallos = []


def falla(msg):
    fallos.append(msg)
    print("  ✗ " + msg)


def ok(msg):
    print("  ✓ " + msg)


def parsear_hjson(texto):
    """Rutas planas de un hjson con llaves explícitas (ignora comentarios // y
    líneas en blanco; las cadenas '''...''' pueden ocupar varias líneas)."""
    rutas, pila, multilinea = {}, [], None
    for linea in texto.split("\n"):
        if multilinea is not None:
            rutas[multilinea] += "\n" + linea
            if "'''" in linea:
                multilinea = None
            continue
        cruda = linea.strip()
        if not cruda or cruda.startswith("//"):
            continue
        if cruda == "}" or cruda.startswith("} //") or cruda.startswith("},"):
            if pila:
                pila.pop()
            continue
        m = re.match(r"^([^:]+):\s*(.*)$", cruda)
        if not m:
            continue
        clave, valor = m.group(1).strip().strip('"'), m.group(2).strip()
        ruta = ".".join(pila + [clave])
        if valor == "{":
            pila.append(clave)
            continue
        if valor.startswith("'''") and not valor.endswith("'''", 3):
            multilinea = ruta
            rutas[ruta] = valor[3:]
            continue
        rutas[ruta] = valor.strip("'\"")
    return rutas


def hijos(rutas, prefijo):
    return {k[len(prefijo) + 1:]: v for k, v in rutas.items() if k.startswith(prefijo + ".")}


# La raíz común de las claves del hjson. El hjson de la casa es PLANO (Items,
# Eco, Pueblo, Armas… cuelgan directo de la raíz, sin prefijo), pero se calcula
# por si algún día vive bajo un prefijo.
RAIZ_H = ""


def R(clave):
    """Ruta completa de una clave: si RAIZ_H es '' la clave ES la ruta."""
    return f"{RAIZ_H}.{clave}" if RAIZ_H else clave


def umbrales_ok(umbrales):
    return umbrales is not None


def main():
    global RAIZ_H
    hjson = {}
    for idioma in IDIOMAS:
        hjson[idioma] = parsear_hjson((RAIZ / "Localization" / f"{idioma}_Mods.AethonMod.hjson").read_text(encoding="utf-8"))
    # La raíz común: el padre de la clave «Eco.VozJefe». El parser sólo guarda
    # HOJAS (no las llaves «{»), así que se busca una hoja HIJA de Eco.VozJefe
    # y se le quita ese sufijo — en el hjson plano la raíz queda vacía («»).
    muestra = next((k for k in hjson["es-MX"] if "Eco.VozJefe." in k), None)
    if muestra is None:
        print("[sim] VEREDICTO: FALLO ✗ — no hay ninguna clave Eco.VozJefe.* en es-MX")
        sys.exit(1)
    RAIZ_H = muestra.split("Eco.VozJefe.", 1)[0].rstrip(".")
    print(f"[sim] raíz hjson: «{RAIZ_H}» (vacía = hjson plano) · {len(hjson['es-MX'])} claves es-MX")

    print("[sim] 1-2) Eco.VozJefe — paridad es-MX / es-ES / en-US")
    voz = {i: hijos(hjson[i], R("Eco.VozJefe")) for i in IDIOMAS}
    for i in IDIOMAS:
        for otro in IDIOMAS:
            dif = set(voz[i]) ^ set(voz[otro])
            if dif:
                falla(f"VozJefe difiere {i} vs {otro}: {sorted(dif)}")
    ok(f"mismo conjunto de {len(voz['es-MX'])} claves VozJefe en los 3 idiomas" if not fallos else "revisar diferencias")

    print("[sim] 3) las claves que pide el CÓDIGO existen con 1..3 en los 3 idiomas")
    eco = (RAIZ / "Content/Systems/EcoSistema.cs").read_text(encoding="utf-8")
    cuerpo = eco[eco.index("public static string ClaveDeVoz"):eco.index("private static Color ColorDeVoz")]
    pedidas = set(re.findall(r'return "([A-Za-z]+)";', cuerpo))
    pedidas |= set(re.findall(r'Eco\.VozJefe\.([A-Za-z]+)', "\n".join(
        p.read_text(encoding="utf-8") for p in RAIZ.rglob("*.cs")), re.M))
    for sufijo in sorted(pedidas):
        faltan = [f"{i}:{sufijo}{n}" for i in IDIOMAS for n in (1, 2, 3) if sufijo + str(n) not in voz[i]]
        if faltan:
            falla(f"voz {sufijo}: faltan {faltan}")
    ok(f"{len(pedidas)} claves de voz pedidas por código, cada una con 1..3 en los 3 idiomas" if not fallos else "revisar")

    print("[sim] 4) cobertura de los jefes devorables de vanilla")
    # Lista REAL: probe_jefes_v6189 (ShouldBeCountedAsBoss del Terraria.dll) +
    # los boss=true de NPC.SetDefaults 1.4.4 (sondeo de la sonda + SetDefaults).
    JEFES = ["KingSlime", "EyeofCthulhu", "EaterofWorldsHead", "BrainofCthulhu", "QueenBee", "SkeletronHead",
             "WallofFlesh", "QueenSlimeBoss", "Retinazer", "Spazmatism", "TheDestroyer", "SkeletronPrime",
             "Plantera", "Golem", "DukeFishron", "HallowBoss", "CultistBoss", "MoonLordCore", "Deerclops",
             "DungeonGuardian", "MartianSaucer", "MartianSaucerCore", "PirateShip", "DD2Betsy",
             "LunarTowerSolar", "LunarTowerVortex", "LunarTowerNebula", "LunarTowerStardust", "TorchGod"]
    PARTES = ["EaterofWorldsBody", "EaterofWorldsTail", "TheDestroyerBody", "TheDestroyerTail", "WallofFleshEye",
              "MoonLordHead", "MoonLordHand", "GolemHead", "GolemHeadFree", "SkeletronHand", "GolemFistLeft",
              "GolemFistRight", "PrimeCannon", "PrimeSaw", "PrimeVice", "PrimeLaser"]
    for jefe in JEFES:
        if f"NPCID.{jefe}" not in cuerpo:
            falla(f"jefe devorable sin voz: NPCID.{jefe} no está en ClaveDeVoz")
    for parte in PARTES:
        if f"NPCID.{parte}" in cuerpo:
            falla(f"parte de jefe con voz propia (no debe hablar): {parte}")
    ok(f"{len(JEFES)} jefes devorables con voz en ClaveDeVoz; {len(PARTES)} partes en silencio" if not fallos else "revisar")

    print("[sim] 5) claves del MOMENTO DE DEVORAR en los 3 idiomas")
    for clave in ["Armas.GuardianDetenido", "Armas.GuardianNivel", "Devorador.Pedacito"] + [f"Eco.Interior{n}" for n in range(1, 9)]:
        faltan = [i for i in IDIOMAS if R(clave) not in hjson[i]]
        if faltan:
            falla(f"{clave} falta en {faltan}")
    ok("GuardianDetenido (flotante), GuardianNivel (chat), Pedacito (Devoramundo), Interior1-8" if not fallos else "revisar")

    print("[sim] 6) el guardián ya NO habla por el chat")
    fauces = (RAIZ / "Content/Globals/FaucesGlobalNPC.cs").read_text(encoding="utf-8")
    chat_guardian = re.findall(r'(AnunciarAlPortador|Main\.NewText)\([^\n]*GuardianDetenido', fauces)
    flotante = re.findall(r'HablarAlPortador\(p, "Mods\.AethonMod\.Armas\.GuardianDetenido"', fauces)
    if chat_guardian:
        falla(f"GuardianDetenido aún en el chat: {chat_guardian}")
    if len(flotante) != 1:
        falla(f"GuardianDetenido debe flotar por HablarAlPortador exactamente 1 vez (hay {len(flotante)})")
    if not fallos:
        ok("la frase del guardián viaja SOLO por EcoRed.HablarAlPortador (EcoLib flotante)")

    print("[sim] 7) T6 — lore del 120 e inquietud del pueblo")
    # Las claves del libro viven bajo «Pergamino» (LibroDelEternoUI.T →
    # "Mods.AethonMod.Pergamino." + clave); la del Cronista, bajo «Cronista».
    claves_libro = ["LoreSecVI", "LoreEpigrafe5", "LoreVI_P1", "LoreVI_P2", "LoreVI_P3"]
    for clave in ["Cronista.LoreHabla19"] + ["Pergamino." + c for c in claves_libro]:
        faltan = [i for i in IDIOMAS if R(clave) not in hjson[i]]
        if faltan:
            falla(f"{clave} falta en {faltan}")
    for i in IDIOMAS:
        palabras = [len(hjson[i].get(R("Pergamino.LoreVI_P" + str(n)), "").split()) for n in (1, 2, 3)]
        if any(p < 40 or p > 90 for p in palabras):
            falla(f"LoreVI_P1..3 en {i}: palabras {palabras} (se pide 40–90)")
        else:
            ok(f"LoreVI_P1..3 en {i}: {palabras} palabras")
    cronista = (RAIZ / "Content/NPCs/ElCronista.cs").read_text(encoding="utf-8")
    umbrales = re.search(r"UmbralesLore\s*=\s*\{(.*?)\};", cronista, re.S)
    # Sólo los números que ABREN una línea (un dígito suelto en un comentario
    # — «despertar 120, se debe…» — no es una entrada del array).
    valores = [int(x) for x in re.findall(r"^[ \t]*(\d+)[ \t]*,", umbrales.group(1), re.M)] if umbrales_ok(umbrales) else []
    if len(valores) != 20 or valores[-1] != 120:
        falla(f"UmbralesLore debe tener 20 entradas y terminar en 120 (hay {valores})")
    else:
        ok("UmbralesLore: 20 entradas, la última 120 (sección [19])")
    libro = (RAIZ / "Content/UI/LibroDelEternoUI.cs").read_text(encoding="utf-8")
    if '"LoreSecVI"' not in libro:
        falla("la sección [19] no está en el Compendio del libro")
    inq = {i: hijos(hjson[i], R("Pueblo.Inquietud")) for i in IDIOMAS}
    for i in IDIOMAS:
        if set(inq[i]) != set(inq["es-MX"]):
            falla(f"Pueblo.Inquietud difiere {i} vs es-MX: {sorted(set(inq[i]) ^ set(inq['es-MX']))}")
    vecinos = sorted({re.sub(r"\d+$", "", k) for k in inq["es-MX"]})
    if len(vecinos) < 9 or len(inq["es-MX"]) < 18:
        falla(f"inquietud: {len(vecinos)} vecinos / {len(inq['es-MX'])} líneas (mínimo 9 / 18)")
    else:
        ok(f"Pueblo.Inquietud: {len(vecinos)} vecinos, {len(inq['es-MX'])} líneas, simétrico en 3 idiomas")
    codigo = (RAIZ / "Content/Globals/PuebloInquietudNPC.cs").read_text(encoding="utf-8")
    mapa_codigo = set(re.findall(r'\{ NPCID\.\w+, "(\w+)" \}', codigo))
    if mapa_codigo != set(vecinos):
        falla(f"el mapa de PuebloInquietudNPC {sorted(mapa_codigo)} != hjson {vecinos}")
    else:
        ok("el mapa del GlobalNPC y el hjson dicen lo mismo")

    print()
    if fallos:
        print(f"[sim] VEREDICTO: {len(fallos)} FALLO(S) ✗")
        for f in fallos:
            print("   - " + f)
        sys.exit(1)
    print("[sim] VEREDICTO: TODO BIEN ✓ — las voces de la devoración flotan (EcoLib), los 3 idiomas son simétricos, "
          "todos los jefes devorables tienen voz y la pieza del 120 + la inquietud del pueblo existen.")


if __name__ == "__main__":
    main()
