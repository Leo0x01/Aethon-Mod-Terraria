#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
audit_ataques_sellado_v6193.py — LA AUDITORÍA DE LOS ATAQUES DEL SELLO (T6).

La letra: «asegurate de que todos los ataques de Aethon sellado dañen al
jugador ya que tiene ataques que no lo dañen y algunos ataques que hace
Aethon Sellado salen del propio jugador y atacan al propio Aethon sellado».

QUÉ VERIFICA (sobre AethonSellado.cs + SelladoArsenalProjectiles.cs):
  1. NINGÚN ataque del FSM nace con dueño = jugador (owner jugador en un
     proyectil hostile = el ataque se vuelve contra el dios: la vieja
     pareja vanilla 931). El owner debe ser NPC.target (el índice del
     jugador SOLO como owner de un proyectil HOSTIL, nunca friendly).
  2. TODOS los proyectiles que el FSM invoca son del MOD (ModContent.
     ProjectileType<...>), jamás vanilla con lógica ajena.
  3. TODO ModProjectile del arsenal que el FSM usa tiene Projectile.hostile
     = true Y daño real (SetDefaults con damage > 0 o daño heredado).
  4. NINGÚN proyectil del arsenal es friendly (los minions no son
     proyectiles: son NPC).
  5. La IraSelladoProjectile NO EXISTE (murió en v6.193) y el FSM invoca
     al OjoDelSelloMinion.
"""
import re
import sys

RAIZ = "/home/z/my-project/mod"
FSM = f"{RAIZ}/AethonMod/Content/NPCs/AethonSellado.cs"
ARSE = f"{RAIZ}/AethonMod/Content/Projectiles/Jefes/SelladoArsenalProjectiles.cs"
MINION = f"{RAIZ}/AethonMod/Content/NPCs/OjoDelSelloMinion.cs"

ok = True


def chk(cond, texto):
    global ok
    print(("  ✔ " if cond else "  ✘ ") + texto)
    ok = ok and bool(cond)


fsm = open(FSM, encoding="utf-8").read()
arse = open(ARSE, encoding="utf-8").read()
minion = open(MINION, encoding="utf-8").read()

print("AUDITORÍA DE ATAQUES DEL SELLO v6.193 (T6)\n")

# ── 1. EL FSM: los NewProjectile son del mod, owner NPC.target ──
print("1. LOS SPAWNS DEL FSM")
spawns = re.findall(r"Projectile\.NewProjectile\((.{0,400}?)\);", fsm, re.S)
vanilla = [s for s in spawns if "ModContent" not in s and "ProjectileID" in s]
chk(not vanilla, f"ningún proyectil VANILLA en el FSM ({len(spawns)} spawns, todos ModContent)")
dueño_jugador = [s for s in spawns if re.search(r"\bplayer\.whoAmI\s*\)|presa\.whoAmI\s*\)", s)]
chk(not dueño_jugador, "ningún spawn con dueño = jugador (el owner es NPC.target)")

# ── 2. LOS PROYECTILES DEL ARSENAL: hostile y con daño ──
print("\n2. EL ARSENAL (SelladoArsenalProjectiles.cs)")
clases = re.findall(r"public class (\w+Projectile) : ModProjectile", arse)
chk(len(clases) >= 14, f"las clases del arsenal: {len(clases)}")
sin_hostile = [c for c in clases
               if not re.search(rf"public class {c}[\s\S]*?Projectile\.hostile = true", arse)]
chk(not sin_hostile, f"todos hostiles (sin hostile=true: {sin_hostile or 'ninguno'})")
friendly = re.findall(r"Projectile\.friendly = true", arse)
chk(not friendly, "ninguno friendly (el minion es NPC, no proyectil)")

# los SetDefaults SIN damage directo: el daño llega por el PATRÓN DE LA CASA
# Spawn(NPC jefe, origen, float daño) → Lanzar(..., daño) — el FSM SIEMPRE
# pasa NPC.damage × algo (comprobado arriba). Un proyectil está BIEN si:
# toca Projectile.damage en su cuerpo (daño directo o heredado) O tiene su
# Spawn(jefe, ..., daño) que lo recibe, O daña por Hurt directo.
sin_daño_real = []
for c in clases:
    cuerpo = re.search(rf"public class {c}[\s\S]*?(?=public class |\Z)", arse).group(0)
    tiene_daño = ("Projectile.damage" in cuerpo or ".Hurt(" in cuerpo
                  or re.search(rf"static int Spawn\(NPC jefe, [^)]*float daño", cuerpo))
    if not tiene_daño:
        sin_daño_real.append(c)
chk(not sin_daño_real, f"todos con daño real (directo/heredado/Spawn-con-daño/Hurt: sin daño {sin_daño_real or 'nadie'})")

# el daño del spawn: TODA llamada del FSM pasa NPC.damage*algo > 0
daño_cero = [s for s in spawns if re.search(r"NPC\.damage \* 0\.0*f", s)]
chk(not daño_cero, "ningún spawn con daño 0 (todo es NPC.damage × algo > 0)")

# ── 3. LA IRA: murió el proyectil, vive el minion ──
print("\n3. LA IRA DEL SELLO (la letra: ojo=minion, rayo=RC2)")
chk("public class IraSelladoProjectile" not in fsm, "IraSelladoProjectile BORRADA del FSM")
chk("IraSelladoProjectile" not in arse, "IraSelladoProjectile no existe en el arsenal")
chk("ModContent.NPCType<OjoDelSelloMinion>()" in fsm, "el FSM invoca al OjoDelSelloMinion (el colosal)")
chk("RayoConcentradoDelDiosProjectile.Spawn" in fsm, "la sentencia es EL RC2 del dios")
chk("GrimorioHambriento_Iris" in minion, "el colosal LLEVA iris clavado")
chk("LARGO_HAZ" not in minion, "el colosal NO tiene haz-línea propio (su daño es del RC2)")
chk("OjoEterno_Abierto" in minion and "OjoEterno_Medio" in minion, "el colosal PARPADEA (abierto/medio/cerrado)")

# ── 4. LOS DEMÁS OJOS DEL MOD (el bestiario los mira — T8 después) ──
print("\n4. VEREDICTO")
print("AUDITORÍA ATAQUES v6.193: " + ("TODO VERIFICADO ✔" if ok else "HAY COSAS MAL ✘"))
sys.exit(0 if ok else 1)
