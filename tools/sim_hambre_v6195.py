#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
sim_hambre_v6195.py — EL SIMULADOR DE LA REGLA DEL HAMBRE (T8, v6.195).

La letra (transcripción literal del usuario, sin tildes en el
original): «todas las criaturas disminuyen el hambre del grimorio en
1% y los jefes en 10%, pero si la criatura sale de una estatua estas
le dan hambre o sea vuelven al grimorio del eterno mas hambriento,
cada criatura aumenta su hambre de 1% a 5%, dandole mas hambre al
grimorio y de esa forma activando mas rapido las oleadas de hambre,
es la forma que tiene el mod para farmear esencias del eterno».
La letra no dice QUÉ decide entre 1% y 5%: se interpreta como la
rareza de la criatura (sus estrellas del bestiario, 1★…5★).

El sim es un PUERTO FIEL de las dos funciones de C#
(GrimoireEternal.CambioHambrePorPresa y GrimoireEternal.SumarHambre) y
antes de simular exige que el C# SIGA diciendo lo mismo (las constantes
y las ramas se leen del archivo: si alguien cambia el −10 % o el
×estrellas, el sim se rompe en vez de aprobar otra regla).

HECHOS DE tML LEÍDOS EN EL IL DE REFERENCIA (no de memoria) que la
regla respeta — el sim los reproduce:
  · El Devorador de Mundos NO nace con boss = true en NINGUNA pieza
    (NPC.SetDefaults: tipos 13, 14 y 15); se parte pieza a pieza y
    vanilla corona con boss = true a LA ÚLTIMA PIEZA QUE MUERE, sea
    cabeza, cuerpo o cola (NPC.DropEoWLoot → NPCLoot → OnKill).
  · Los Gemelos: vanilla le QUITA la corona al primero que cae
    (DoDeathEvents_BeforeLoot) — son para el botín; siguen siendo jefes.
  · Los segmentos de los gusanos enlazan con realLife (otro npc).

Qué se prueba:
  1. LA TABLA — criatura −1 %, jefe −10 %, parte de jefe 0 %, eslabón de
     gusano 0 %, presa de estatua +1 %…+5 % por estrellas.
  2. UN JEFE, UN FESTÍN — el Devorador de Mundos entero (41 piezas)
     baja 10 % EN TOTAL, muera primero la cabeza, un cuerpo o la cola;
     el Destructor, el Señor de la Luna y el Muro: 10 % cada uno.
  3. LOS GEMELOS — dos cuerpos, dos festines (20 %).
  4. LA CADENA ENTERA — la sombra del libro se lo traga de un bocado:
     10 % (nadie corona a nadie en esa muerte).
  5. LAS OLEADAS — el jefe aislado (tipo 0, sello) paga 10 %; sus
     segmentos 0.
  6. LOS TOPES — el hambre nunca sale de [0, 1]; NaN/infinito/null no
     mueven nada.
  7. LA GRANJA — una estatua de 3★ sube 3 % por criatura y las
     criaturas de verdad devuelven 1 %.
"""
import math
import sys
from pathlib import Path

MOD = Path("/home/z/my-project/mod/AethonMod")
HAMBRE_CS = MOD / "Content/Weapons/GrimoireEternal.cs"
XP_CS = MOD / "Content/Systems/ShardLevelSystem.cs"
fallos = []


def chk(cond, texto):
    print(("  ✔ " if cond else "  ✘ ") + texto)
    if not cond:
        fallos.append(texto)


def cerca(a, b, tol=1e-9):
    return abs(a - b) <= tol


# ═══════════════ EL C# SIGA DICIENDO LO MISMO ═══════════════
csharp = HAMBRE_CS.read_text(encoding="utf-8")
regla = csharp[csharp.index("internal static float CambioHambrePorPresa"):csharp.index("internal static void SumarHambre")]
chk("return 0.01f * estrellas;" in regla, "el C#: la presa de estatua da 0,01 × estrellas")
chk("if (cadenaEntera) return -0.10f;" in regla and "return presa.boss ? -0.10f : 0f;" in regla,
    "el C#: el Devorador de Mundos manda por LA CORONA de vanilla (y la cadena entera)")
chk("presa.realLife >= 0 && presa.realLife != presa.whoAmI)\n                return 0f;" in regla,
    "el C#: el eslabón de un gusano no mueve el hambre")
chk("if (ShardLevelSystem.EsParteDeJefe(presa))\n                return 0f;" in regla,
    "el C#: la parte en cascada de vanilla no mueve el hambre")
chk("bool gemelo = presa.type == Terraria.ID.NPCID.Retinazer" in regla, "el C#: los Gemelos siempre son jefes")
chk("return -0.10f;" in regla and "return -0.01f;" in regla, "el C#: el jefe −0,10 y la criatura −0,01")
chk("presa.SpawnedFromStatue" in regla, "el C#: la estatua se lee de NPC.SpawnedFromStatue")
chk("Math.Clamp(libro.Hambre + cambio, 0f, 1f)" in csharp, "el C#: el hambre vive entre 0 y 1")
chk("float.IsNaN(cambio) || float.IsInfinity(cambio)" in csharp, "el C#: NaN e infinito no mueven el hambre")
xp_cs = XP_CS.read_text(encoding="utf-8")
chk("public static int XPForNPC(NPC npc, int nivelGrimorio, bool cadenaEntera = false)" in xp_cs
    and "if (delDevorador)" in xp_cs and "bool gemelo = npc.type == NPCID.Retinazer" in xp_cs
    and "if (npc.realLife >= 0 && npc.realLife != npc.whoAmI) return 0;" in xp_cs,
    "el C#: la XP usa LA MISMA regla (corona del Devorador, eslabones, Gemelos)")
absor = (MOD / "Content/Weapons/GrimorioHambrientoNervioso.cs").read_text(encoding="utf-8")
chk("CambioHambrePorPresa(paraXP, cadenaEntera: true)" in absor and "XPForNPC(presa, nivelLibro, cadenaEntera: true)" in absor,
    "el C#: la sombra que devora la cadena entera lo declara (hambre y XP)")

# ═══════════════ EL PUERTO FIEL ═══════════════
CABEZA_EOW, CUERPO_EOW, COLA_EOW = 13, 14, 15
PARTES_VANILLA = {14, 15, 135, 136, 114, 396, 397, 246, 249}   # EsParteDeJefe
GEMELOS = {125, 126}


class Presa:
    def __init__(self, tipo=0, boss=False, estatua=False, estrellas=1, real_life=-1, sello_jefe=False):
        self.type, self.boss, self.estatua = tipo, boss, estatua
        self.estrellas = estrellas
        self.who_am_i = 7
        self.real_life = real_life
        self.jefe_reservado = sello_jefe    # OleadaNPC.JefeVerdadero (los jefes de oleada aislados)


def jefe_verdadero(p):
    return p.jefe_reservado or p.boss


def cambio_hambre_por_presa(presa, cadena_entera=False):
    if presa is None:
        return 0.0
    if presa.estatua:
        estrellas = min(5, max(1, presa.estrellas))
        return 0.01 * estrellas
    if presa.type in (CABEZA_EOW, CUERPO_EOW, COLA_EOW):
        if cadena_entera:
            return -0.10
        return -0.10 if presa.boss else 0.0
    if presa.real_life >= 0 and presa.real_life != presa.who_am_i:
        return 0.0
    if presa.type in PARTES_VANILLA:
        return 0.0
    if presa.type in GEMELOS or jefe_verdadero(presa):
        return -0.10
    return -0.01


class Libro:
    def __init__(self, hambre=0.5):
        self.Hambre = hambre

    def sumar(self, cambio):
        if cambio == 0.0 or math.isnan(cambio) or math.isinf(cambio):
            return
        self.Hambre = min(1.0, max(0.0, self.Hambre + cambio))


def muere_gusano_del_mundo(orden):
    """Las piezas de un Devorador de Mundos mueren en `orden` (lista de
    tipos 13/14/15); vanilla corona con boss = true SOLO a la última."""
    total = 0.0
    for k, tipo in enumerate(orden):
        ultima = k == len(orden) - 1
        total += cambio_hambre_por_presa(Presa(tipo=tipo, boss=ultima))
    return total


print("== SIM DE LA REGLA DEL HAMBRE (v6.195 · T8) ==")

# ── 1. LA TABLA ──
print("\n1. LA TABLA DE LA LETRA")
chk(cerca(cambio_hambre_por_presa(Presa()), -0.01), "criatura de verdad: −1 %")
chk(cerca(cambio_hambre_por_presa(Presa(boss=True)), -0.10), "jefe (la bandera boss): −10 %")
chk(cerca(cambio_hambre_por_presa(Presa(sello_jefe=True)), -0.10), "jefe de oleada aislado (boss = false, con sello): −10 %")
chk(cerca(cambio_hambre_por_presa(Presa(tipo=135)), 0.0), "cuerpo del Destructor (135): 0 %")
chk(cerca(cambio_hambre_por_presa(Presa(tipo=114)), 0.0), "ojo del Muro de Carne (114): 0 %")
chk(cerca(cambio_hambre_por_presa(Presa(tipo=396)), 0.0), "cabeza del Señor de la Luna (396): 0 %")
chk(cerca(cambio_hambre_por_presa(Presa(tipo=249)), 0.0), "cabeza libre del Golem (249): 0 %")
chk(cerca(cambio_hambre_por_presa(Presa(tipo=777, real_life=3)), 0.0), "segmento de un gusano de otro mod (realLife → otro npc): 0 %")
chk(cerca(cambio_hambre_por_presa(Presa(tipo=777)), -0.01), "NPC suelto con realLife = −1: criatura −1 %")
for e in range(1, 6):
    chk(cerca(cambio_hambre_por_presa(Presa(estatua=True, estrellas=e)), 0.01 * e),
        f"criatura de estatua de {e}★: +{e} %")
chk(cerca(cambio_hambre_por_presa(Presa(estatua=True, estrellas=0)), 0.01), "estatua sin estrellas (0): +1 % (piso)")
chk(cerca(cambio_hambre_por_presa(Presa(estatua=True, estrellas=9)), 0.05), "estatua de 9★ (no existe): +5 % (tope)")
chk(cerca(cambio_hambre_por_presa(Presa(estatua=True, boss=True, estrellas=5)), 0.05),
    "jefe salido de una estatua (sólo posible desde otros mods): también DA hambre (+5 %)")
chk(cerca(cambio_hambre_por_presa(Presa(tipo=14, estatua=True, estrellas=2)), 0.02),
    "la ley de las estatuas va ANTES que la del Devorador: +2 %")
chk(cerca(cambio_hambre_por_presa(None), 0.0), "presa nula: 0 %")

# ── 2. UN JEFE, UN FESTÍN ──
print("\n2. UN JEFE, UN FESTÍN — el Devorador de Mundos entero (41 piezas, cada una con su vida)")
cabeza_y_cuerpos = [CABEZA_EOW] + [CUERPO_EOW] * 39 + [COLA_EOW]
chk(cerca(muere_gusano_del_mundo(cabeza_y_cuerpos), -0.10), "la cabeza muere PRIMERO y la cola la corona: −10 % en total")
chk(cerca(muere_gusano_del_mundo([CUERPO_EOW] * 40 + [CABEZA_EOW]), -0.10), "cuarenta cuerpos y al final la cabeza: −10 % en total")
chk(cerca(muere_gusano_del_mundo(list(reversed(cabeza_y_cuerpos))), -0.10), "la cola muere primero y un cuerpo es el coronado: −10 % en total")
libro = Libro(0.80)
for k, tipo in enumerate(cabeza_y_cuerpos):
    libro.sumar(cambio_hambre_por_presa(Presa(tipo=tipo, boss=(k == 40))))
chk(cerca(libro.Hambre, 0.70), f"el libro pasa de 80 % a {libro.Hambre*100:.0f} %")
print("     (antes de la v6.195: 41 × −10 % = −410 % · primer parche de esta versión: la cabeza −1 % y 0 para el resto)")
destructor = sum(cambio_hambre_por_presa(Presa(tipo=134, boss=True)) if k == 0
                 else cambio_hambre_por_presa(Presa(tipo=135 if k < 82 else 136, real_life=0)) for k in range(83))
chk(cerca(destructor, -0.10), "el Destructor entero (cabeza + 80 cuerpos + cola): −10 %")
lord = (cambio_hambre_por_presa(Presa(tipo=398, boss=True)) + cambio_hambre_por_presa(Presa(tipo=396, real_life=0)) * 1
        + cambio_hambre_por_presa(Presa(tipo=397, real_life=0)) * 2)
chk(cerca(lord, -0.10), "el Señor de la Luna (núcleo + cabeza + dos manos): −10 %")
muro = cambio_hambre_por_presa(Presa(tipo=113, boss=True)) + cambio_hambre_por_presa(Presa(tipo=114, real_life=0))
chk(cerca(muro, -0.10), "el Muro de Carne (boca + ojo): −10 %")

# ── 3. LOS GEMELOS ──
print("\n3. LOS GEMELOS — dos cuerpos, dos festines")
chk(cerca(cambio_hambre_por_presa(Presa(tipo=125, boss=False)), -0.10), "el primer gemelo (vanilla le quitó la corona): −10 % igual")
chk(cerca(cambio_hambre_por_presa(Presa(tipo=126, boss=True)), -0.10), "el último gemelo: −10 %")
chk(cerca(cambio_hambre_por_presa(Presa(tipo=125)) + cambio_hambre_por_presa(Presa(tipo=126, boss=True)), -0.20),
    "los dos: −20 % (cada uno cobra SU festín)")

# ── 4. LA CADENA ENTERA ──
print("\n4. LA CADENA ENTERA (la sombra del libro devora al Devorador de un bocado)")
chk(cerca(cambio_hambre_por_presa(Presa(tipo=13, boss=False), cadena_entera=True), -0.10),
    "el principal (cabeza sin corona) con cadenaEntera: −10 %")
chk(cerca(cambio_hambre_por_presa(Presa(tipo=13, boss=False)), 0.0), "la misma cabeza sin corona en una muerte suelta: 0 % (el festín es de la pieza coronada)")
chk(cerca(cambio_hambre_por_presa(Presa(tipo=4, boss=True), cadena_entera=True), -0.10),
    "cadenaEntera en un jefe de una pieza (Ojo de Cthulhu): −10 %, sin efecto extra")
chk(cerca(cambio_hambre_por_presa(Presa(), cadena_entera=True), -0.01), "cadenaEntera en una criatura: −1 %, sin efecto extra")

# ── 5. LAS OLEADAS ──
print("\n5. LAS OLEADAS (el jefe muere aislado: tipo 0, boss = false, el sello lo nombra)")
chk(cerca(cambio_hambre_por_presa(Presa(tipo=0, sello_jefe=True)), -0.10), "jefe de oleada aislado: −10 %")
chk(cerca(cambio_hambre_por_presa(Presa(tipo=0, sello_jefe=True, real_life=3)), 0.0), "segmento enlazado de un jefe de oleada: 0 %")
oleada_eow = 0.0
for k in range(41):
    oleada_eow += cambio_hambre_por_presa(Presa(tipo=13 if k == 0 else 14, boss=(k == 40), sello_jefe=True))
chk(cerca(oleada_eow, -0.10), "el Devorador de una oleada (las piezas llevan el sello y NO se aíslan: mandan su tipo): −10 %")

# ── 6. LOS TOPES ──
print("\n6. LOS TOPES Y LOS VENENOS")
libro = Libro(0.05)
for _ in range(10):
    libro.sumar(-0.01)
chk(cerca(libro.Hambre, 0.0), "diez criaturas sobre un 5 %: el hambre queda en 0 % (nunca negativa)")
libro = Libro(0.98)
for _ in range(10):
    libro.sumar(0.05)
chk(cerca(libro.Hambre, 1.0), "diez presas de estatua de 5★ sobre un 98 %: queda en 100 % (nunca rebosa)")
libro = Libro(0.5)
libro.sumar(float("nan")); libro.sumar(float("inf")); libro.sumar(-float("inf")); libro.sumar(0.0)
chk(cerca(libro.Hambre, 0.5), "NaN, ±infinito y cero no mueven el hambre")

# ── 7. LA GRANJA ──
print("\n7. LA GRANJA (la letra: «es la forma que tiene el mod para farmear esencias del eterno»)")
libro = Libro(0.0)
golpes = 0
while libro.Hambre < 1.0 and golpes < 1000:
    libro.sumar(cambio_hambre_por_presa(Presa(estatua=True, estrellas=3)))
    golpes += 1
chk(golpes == 34 and cerca(libro.Hambre, 1.0), f"una estatua de 3★ llena un libro vacío en {golpes} criaturas (+3 % cada una: 33 → 99 %, la 34ª lo cierra)")
hambre, oleadas = 1.0, 0
while hambre >= 0.25 and oleadas < 1000:
    for _ in range(3):
        hambre = min(1.0, max(0.0, hambre + cambio_hambre_por_presa(Presa())))
    oleadas += 1
chk(oleadas == 25, f"desde el 100 %, a 3 criaturas de verdad por oleada, el libro baja al 25 % en {oleadas} oleadas (75 criaturas)")
libro, jefes = Libro(1.0), 0
while libro.Hambre > 1e-9 and jefes < 1000:
    libro.sumar(cambio_hambre_por_presa(Presa(boss=True)))
    jefes += 1
chk(jefes == 10, f"diez jefes vacían un libro lleno ({jefes} × −10 %)")
for e in range(1, 6):
    print(f"     · estatua de {e}★: {math.ceil(100 / e):>3} criaturas llenan un libro vacío · "
          f"{e} criatura(s) de verdad devuelven lo que una de estatua dio")
print("     · un jefe devorado devuelve el hambre de 10 criaturas de verdad · 10 jefes vacían un libro lleno")

print("\nVEREDICTO HAMBRE v6.195: " + ("✔ TODO VERDE" if not fallos else f"✘ {len(fallos)} FALLOS: {fallos}"))
sys.exit(0 if not fallos else 1)
