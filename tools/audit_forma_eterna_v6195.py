#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
audit_forma_eterna_v6195.py — LA AUDITORÍA DE LA FORMA ETERNA (T10, v6.195).

La letra: «La Forma Eterna es el único accesorio del mod, se obtiene al
completar el despertar 120 (auditar)».

Lo que la auditoría comprueba en el CÓDIGO (nada de memoria):

  A. EL INVENTARIO DE ACCESORIOS — todos los ítems con
     `Item.accessory = true`, clasificados. Un accesorio NUEVO que
     aparezca sin pasar por aquí rompe la auditoría (la lista es
     cerrada a propósito).
  B. LA FORMA ETERNA ES LA ÚNICA DEFINITIVA — porta los stats de los
     dos sellos, el aura del vacío, la inmunidad a las caídas y el
     vuelo; y NADA SE ACUMULA CON ELLA: los dos sellos se apagan cuando
     ella está puesta (SellosDeLaCasa.LlevaLaFormaEterna) y el aura sólo
     permite un ancla por jugador.
  C. LA OBTENCIÓN — el despertar TERMINA en 120 (NivelMax) y el 120 es
     la manifestación (NivelManifestacion): allí el grimorio convierte su
     forma en el ítem (ConvertirLaForma → QuickSpawnItem), una vez POR
     LIBRO; NO hay receta; la única otra vía es el kit de pruebas (la
     Bolsa de la Forma Eterna, que la regla de la casa entrega al entrar
     al mundo).

Índices verificados contra el tML de referencia (Terraria.Player,
UpdateEquips): los huecos FUNCIONALES son armor[3..9] (ApplyEquipFunctional)
y los de VANIDAD armor[13..19] (ApplyEquipVanity).
"""
import re
import sys
from pathlib import Path

MOD = Path("/home/z/my-project/mod")
SRC = MOD / "AethonMod"

fallos = []


def chk(cond, texto):
    print(("  ✔ " if cond else "  ✘ ") + texto)
    if not cond:
        fallos.append(texto)


def leo(rel):
    return (SRC / rel).read_text(encoding="utf-8")


print("== AUDITORÍA DE LA FORMA ETERNA (v6.195 · T10) ==")

# ── A. EL INVENTARIO ──
print("\nA. EL INVENTARIO DE ACCESORIOS (Item.accessory = true)")
patron = re.compile(r"public\s+(?:abstract\s+)?class\s+(\w+)\s*:\s*(?:ModItem|\w*AlasPrismaBase)")
inventario = []
for cs in sorted(SRC.rglob("*.cs")):
    texto = leo(cs.relative_to(SRC))
    if not re.search(r"Item\.accessory\s*=\s*true", texto):
        continue
    # cada línea de accesorio pertenece a la clase más cercana POR ENCIMA
    # (un archivo puede traer dos sellos o dos cosméticos)
    lineas = texto.split("\n")
    clases_del_archivo = []
    for i, ln in enumerate(lineas):
        if re.search(r"Item\.accessory\s*=\s*true", ln):
            clase = None
            for j in range(i, -1, -1):
                m = patron.search(lineas[j])
                if m:
                    clase = m.group(1)
                    break
            if clase and clase not in clases_del_archivo:
                clases_del_archivo.append(clase)
    for clase in clases_del_archivo:
        inventario.append((clase, str(cs.relative_to(SRC))))

# las alas: la base declara el accesorio; sus hijas lo heredan (viven en
# tres archivos)
n_alas = 0
for cs in SRC.rglob("*.cs"):
    n_alas += len(re.findall(r"class\s+\w+\s*:\s*AlasPrismaBase\b", leo(cs.relative_to(SRC))))

CONOCIDOS = {
    "FormaEternaItem": "LA FORMA ETERNA — la definitiva (2 sellos + aura + alas)",
    "SelloGenesisItem": "sello original funcional (stats del sabio) — fabricable",
    "AnillosSolRunicoItem": "sello original funcional (stats del guerrero) — fabricable",
    "AuraDeJuicio2Item": "el Aura del Vacío original (sin stats: sólo el ancla)",
    "VoidCrownItem": "cosmético", "RuneCrownItem": "cosmético",
    "AnilloRunicoDorsalItem": "cosmético", "BrilloSolarItem": "cosmético",
    "FormaAscendidaItem": "cosmético", "FormaAscendidaDosItem": "cosmético",
    "FormaAscendidaTresItem": "cosmético", "FormaAscendidaCuatroItem": "cosmético",
    "FormaAscendidaOchoItem": "cosmético", "BrasaDelEclipseItem": "cosmético",
    "HaloArcoirisItem": "cosmético", "AlasPrismaBase": "base de las alas (vuelo)",
}
desconocidos = [c for c, _ in inventario if c not in CONOCIDOS]
for clase, ruta in inventario:
    print(f"     · {clase:<26} {CONOCIDOS.get(clase, 'SIN CLASIFICAR'):<58} {ruta}")
print(f"     · {'(las alas)':<26} {n_alas} clases hijas de AlasPrismaBase: heredan accesorio + vuelo")
chk(not desconocidos, f"inventario cerrado: {len(inventario)} clases + {n_alas} alas, ninguna sin clasificar"
    + ("" if not desconocidos else f" — NUEVAS: {desconocidos}"))
funcionales = [c for c in ("SelloGenesisItem", "AnillosSolRunicoItem", "AuraDeJuicio2Item") if any(c == k for k, _ in inventario)]
print(f"\n   VERDAD DE LA LETRA: «el único accesorio» — NO es el único ítem de accesorio;")
print(f"   es la ÚNICA DEFINITIVA. La acompañan {len(funcionales)} originales funcionales,")
print(f"   {len(inventario) - 1 - len(funcionales) - 1} cosméticos y {n_alas} alas.")

# ── B. LA DEFINITIVA ──
print("\nB. LA FORMA ETERNA ES LA ÚNICA DEFINITIVA (y nada se acumula con ella)")
fe = leo("Content/Items/Cosmetics/FormaEternaItem.cs")
chk("Item.accessory = true" in fe, "es un accesorio")
for stat in ("player.statManaMax2 += 40;", "player.GetDamage(DamageClass.Magic) += 0.08f;",
             "player.GetCritChance(DamageClass.Magic) += 4f;", "player.lifeRegen += 2;",
             "player.GetDamage(DamageClass.Melee) += 0.08f;",
             "player.GetCritChance(DamageClass.Melee) += 3f;", "player.statDefense += 3;"):
    chk(stat in fe, f"porta «{stat}»")
sellos = leo("Content/Items/Accessories/SellosAccesoriosItems.cs")
for clase in ("SelloGenesisItem", "AnillosSolRunicoItem"):
    cuerpo = sellos[sellos.index(f"class {clase}"):]
    cuerpo = cuerpo[:cuerpo.index("public override void ModifyTooltips")]
    chk("SellosDeLaCasa.LlevaLaFormaEterna(player)) return;" in cuerpo,
        f"{clase}: se apaga si La Forma Eterna está puesta (no se acumula)")
chk("for (int i = 3; i < 10 && i < player.armor.Length; i++)" in sellos,
    "el escaneo de la Forma puesta mira SOLO los huecos funcionales (armor[3..9])")
chk("ModContent.ProjectileType<AuraJuicio2Ancla>()" in fe and "player.ownedProjectileCounts[tipoAncla] < 1" in fe,
    "el aura del vacío: un solo ancla por jugador (no se acumula con el original)")
chk("player.noFallDmg = true" in fe and "player.wingTime = player.wingTimeMax" in fe,
    "inmunidad a las caídas y vuelo infinito (las alas rúnicas fusionadas)")

# ── C. LA OBTENCIÓN ──
print("\nC. LA OBTENCIÓN: al completar el despertar 120")
dg = leo("Content/Systems/DespertarGrimorio.cs")
m_max = re.search(r"const\s+int\s+NivelMax\s*=\s*(\d+)", dg)
m_man = re.search(r"const\s+int\s+NivelManifestacion\s*=\s*(\d+)", dg)
chk(m_max and m_max.group(1) == "120", "el despertar TERMINA en 120 (NivelMax = 120)")
chk(m_man and m_man.group(1) == "120", "la manifestación ES el 120 (NivelManifestacion = 120)")
sis = leo("Content/Systems/DespertarGrimorioSistema.cs")
chk("fe?.ConstruirParte(12);" in sis and "nivel >= DespertarGrimorio.NivelFormaInicio" in sis
    and "nivel <= DespertarGrimorio.NivelManifestacion" in sis,
    "al subir al 120 el sistema llama ConstruirParte(12) — la 12ª parte")
fep = leo("Content/Players/FormaEternaPlayer.cs")
chk("alma.FormasPartes >= PartesTotales && !alma.FormaEscupida" in fep
    and "ConvertirLaForma(libro, alma)" in fep,
    "con las 12 partes (y ese libro sin escupir) llega LA CONVERSIÓN — una vez POR LIBRO")
chk("ModContent.ItemType<Items.Cosmetics.FormaEternaItem>(), 1);" in fep,
    "la conversión hace nacer el ítem La Forma Eterna")
chk("AddRecipes" not in fe, "La Forma Eterna NO tiene receta")
recetas_otras = []
for cs in SRC.rglob("*.cs"):
    t = leo(cs.relative_to(SRC))
    if cs.name != "FormaEternaItem.cs" and cs.name != "FormaEternaPlayer.cs" and "ItemType<Items.Cosmetics.FormaEternaItem>()" in t \
            and ("CreateRecipe" in t or "AddIngredient" in t or "RecipeGroup" in t):
        recetas_otras.append(str(cs.relative_to(SRC)))
chk(not recetas_otras, f"ninguna receta la fabrica desde otro archivo{' — ' + str(recetas_otras) if recetas_otras else ''}")
sp = leo("Content/Players/ShardPlayer.cs")
chk("Bolsas.BolsaFormaEterna>()" in sp and "EntregarRegaloDePruebas" in sp,
    "la única otra vía es el KIT DE PRUEBAS (Bolsa de la Forma Eterna al entrar al mundo)")
print("\n   NOTA: el kit de pruebas la entrega al ENTRAR al mundo (la regla de la casa para")
print("   probar); la vía de JUEGO es la conversión del despertar 120, una por grimorio.")

print("\nVEREDICTO AUDITORÍA FORMA ETERNA v6.195: " + ("✔ TODO VERDE" if not fallos else f"✘ {len(fallos)} FALLOS"))
return_code = 0 if not fallos else 1
sys.exit(return_code)
