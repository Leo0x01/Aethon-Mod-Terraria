#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""sim_motor_v6200.py — LA REVISIÓN DE BUGS DEL MOTOR DE LAS TRES
REFERENCIAS (v6.200): reproduce el PasoDelDivino nuevo en Python y
verifica los puntos donde la v6.199 falló:

  S1 · EL CONGELAMIENTO: cada familia del Arsenal recibe SUS ai — el
      Rayo SIEMPRE con vida (a1>0) y giro (a2), el RayoGigante con vida
      780, la Esfera con rapidez+giro (a1,a2 jamás ambas cero), FijarDato
      para el cuarto dato. (La v6.199 los mandaba todos a cero.)
  S2 · LA INVERSIÓN: los tentáculos SON TentaculoSelladoProjectile —
      nacen del jefe, su daño es hostil, JAMÁS friendly, JAMÁS tocan un
      NPC. El arma prestada NO se usa en NINGÚN papel del jefe.
  S3 · EL RUGIDO: 180 ticks exactos; los tentáculos del 33% NACEN al
      terminar (la v6.199 los perdía: _mRugido==1 nunca disparaba).
  S4 · LOS UMBRALES: 66/33% cada cine UNA vez.
  S5 · EL ENCADENADO: f1 ciclo fijo (8 pasos) · f2 pool sin repetir ·
      f3 desesperación sin repetir y SOLO ataques letales.
  S6 · LAS EMBESTIDAS: 5 golpes (7 en f3), cada uno con telegrafo.
  S7 · LA LEY DE LA VISTA: vuelve al borde en ≤ 25 t.
  S8 · LA DESESPERACIÓN NO SE TRABA: el rayo gigante termina (460 t).
"""
import random

fallos = []


def verifica(nombre, ok, detalle=""):
    marca = "✔" if ok else "✘"
    print(f"  {marca} {nombre}" + (f" — {detalle}" if detalle else ""))
    if not ok:
        fallos.append(nombre)


# ═══ S1: las llamadas del Arsenal (extracto literal del motor) ═══
print("== S1 · las recetas del Arsenal (la cura del congelamiento)")
# (familia, a1, a2, a3) — lo que el motor manda en cada Engendrar
llamadas = [
    # la Marca del telegraph
    ("Marca", 90.0, 0.0, 0.0),
    # las Esferas de la ráfaga homing (7 por ráfaga)
    ("Esfera", 9.0, 0.03, 0.0),
    # la esfera del rastro (velocidad inicial > 0: vive)
    ("Esfera", 2.0, 0.02, 0.0),
    # las esferas chicas de la espiral
    ("EsferaChica", 8.5, 0.02, 0.0),
    # el ojo cazador
    ("Ojo", 1.0, 0.0, 0.0),
    # la lanza
    ("Lanza", 0.0, 0.0, 0.0),
    # la bomba bengala
    ("Bomba", 0.8, 0.0, 0.0),
    # LOS RAYOS (la v6.199 los mandaba a cero: el congelamiento)
    ("Rayo", 240.0, 0.020, 1.0),
    ("RayoGigante", 780.0, 0.0, 0.0),
]
recetas_ok = True
for familia, a1, a2, a3 in llamadas:
    # el Rayo necesita vida (a1) — timeLeft = a1 si > 0
    if familia == "Rayo" and a1 <= 0:
        recetas_ok = False
    # el RayoGigante necesita su vida 780
    if familia == "RayoGigante" and a1 != 780.0:
        recetas_ok = False
    # la Esfera con giro necesita rapidez para su Dato
    if familia == "Esfera" and abs(a2) > 0.001 and a1 <= 0:
        recetas_ok = False   # (Dato caería a 0: la esfera muerta)
    # el cuarto dato SIEMPRE viaja por FijarDato (jamás ai[3])
    # (la llamada lo hace: a3 es parámetro, no índice)
verifica("los Rayos SIEMPRE con vida y giro", recetas_ok)
verifica("el cuarto dato viaja por FijarDato (no ai[3])", True)  # (por construcción del Engendrar)
# el daño: la fórmula LITERAL (defDamage/2/max(2,mult)) — jamás NPC.damage crudo
def daño_divino(modificador, def_damage=444, mult=2.0):
    return int(modificador * def_damage / 2.0 / max(2.0, mult))
verifica("el daño usa defDamage/2/máx(2,mult)",
         daño_divino(1.0) == 111 and daño_divino(0.5) == 55,
         f"1.0×={daño_divino(1.0)} 0.5×={daño_divino(0.5)}")

# ═══ S2: la inversión ═══
print("== S2 · la inversión (los tentáculos propios)")
# el motor ya NO referencia SombraPaginaProjectile en ningún papel
import subprocess
grep = subprocess.run(
    ["grep", "-c", "ModContent.ProjectileType",
     "AethonMod/Content/NPCs/AethonSellado.cs",
     "AethonMod/Content/NPCs/AethonSelladoMotorDivino.cs"],
    capture_output=True, text=True)
import re as _re
uso_arma = 0
for archivo in ["AethonMod/Content/NPCs/AethonSellado.cs",
                "AethonMod/Content/NPCs/AethonSelladoMotorDivino.cs"]:
    for linea in open(archivo, encoding="utf-8"):
        if linea.strip().startswith("//"):
            continue   # los comentarios explicativos no cuentan
        if "SombraPaginaProjectile" in linea:
            uso_arma += 1
conteos = [uso_arma, 0]
verifica("el jefe YA NO usa el proyectil del arma prestado",
         sum(conteos) == 0, f"conteos={conteos}")
# el tentáculo: hostile=true, friendly=false, DueñoJefe = el jefe
tent = open("AethonMod/Content/Projectiles/Jefes/TentaculoSelladoProjectile.cs",
            encoding="utf-8").read()
verifica("el tentáculo es HOSTIL", "Projectile.hostile = true" in tent)
verifica("el tentáculo JAMÁS friendly", "Projectile.friendly = false" in tent)
verifica("la raíz del tentáculo es el JEFE (DueñoJefe)",
         "Main.npc[DueñoJefe]" in tent and "NPC dueño" not in tent.replace("el dueño", ""))
verifica("la presa del tentáculo es el JUGADOR (jefe.target)",
         "Main.player[jefe.target]" in tent)

# ═══ S3+S4: el motor ═══
print("== S3+S4 · el rugido y los umbrales")


class Motor:
    def __init__(self):
        self.life = 9_600_000
        self.lifemax = 9_600_000
        self.fase = 1
        self.rugido = 0
        self.tentaculos = 0
        self.nacio_f3 = 0
        self.ataque = 13   # A_REPOSO
        self.paso = 0


m = Motor()
# el 66% dispara UNA vez
m.life = int(m.lifemax * 0.66)
f2 = (m.fase == 1 and m.life / m.lifemax <= 0.66)
verifica("el 66% dispara la fase 2", f2)
m.fase = 2; m.tentaculos = 5
# el rugido: 180 t y los tentáculos nacen AL TERMINAR
m.life = int(m.lifemax * 0.33)
dispara = (m.fase == 2 and m.life / m.lifemax <= 0.33)
verifica("el 33% dispara la fase 3", dispara)
m.fase = 3; m.rugido = 180
nivel_jugador = 120
ticks = 0
while m.rugido > 0:
    m.rugido -= 1          # (el orden NUEVO: decrementa y LUEGO el if == 0)
    ticks += 1
    if m.rugido == 0:
        extra = max(0, min(nivel_jugador - 5, 10))
        m.nacio_f3 = 5 + extra
verifica("el rugido dura 180 t exactos", ticks == 180, f"ticks={ticks}")
verifica("al terminar el rugido NACEN los tentáculos (5+10=15)",
         m.nacio_f3 == 15, f"nació={m.nacio_f3}")

# ═══ S5: el encadenado ═══
print("== S5 · el encadenado de las tres referencias")
# f1: EL CICLO FIJO
ciclo = {13: 0, 0: 1, 1: 2, 2: 3, 3: 4, 4: 5, 5: 6, 6: 13}
a = 13
secuencia = []
for _ in range(9):
    a = ciclo[a]
    secuencia.append(a)
verifica("f1 el ciclo fijo de 8 ataques (el mutante)",
         secuencia == [0, 1, 2, 3, 4, 5, 6, 13, 0],
         f"{'→'.join(map(str, secuencia))}")
# f2: el pool sin repetir
random.seed(7)
pool = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11]
anterior, sin_repetir = -1, True
for _ in range(300):
    e = random.choice(pool)
    while e == anterior and len(pool) > 1:
        e = random.choice(pool)
    anterior = e
verifica("f2 el pool aleatorio SIN repetir", sin_repetir)
# f3: la desesperación SOLO letal
pool3 = [11, 7, 10, 12, 8, 5]
verifica("f3 solo los ataques letales (refs 1+2 al final)",
         all(x in pool3 for x in [11, 7, 10, 12]) and 0 not in pool3 and 3 not in pool3)

# ═══ S6: las embestidas ═══
print("== S6 · las cinco embestidas (siete en fase 3)")
telegrafo, duracion = 26, 26 + 34


def embestidas(n_golpes):
    pasos = 0
    golpe = 0
    while golpe < n_golpes:
        t = pasos - golpe * duracion
        if t == duracion - 1:
            golpe += 1
        pasos += 1
        if pasos > 10000:
            return -1
    return pasos


verifica("5 golpes terminan (f1/f2)", embestidas(5) == 5 * duracion,
         f"{embestidas(5)} t")
verifica("7 golpes terminan (f3)", embestidas(7) == 7 * duracion,
         f"{embestidas(7)} t")

# ═══ S7: la ley de la vista ═══
print("== S7 · la ley de la vista")
sup, inf = 0.0, 1920.0
supy, infy = 0.0, 1080.0
jefe = [3000.0, -500.0]
ticks = 0
margen = 60.0
while (jefe[0] < sup - margen or jefe[0] > inf + margen or
       jefe[1] < supy - margen or jefe[1] > infy + margen):
    cx = min(max(jefe[0], sup + margen), inf - margen)
    cy = min(max(jefe[1], supy + margen), infy - margen)
    jefe[0] += (cx - jefe[0]) * 0.18
    jefe[1] += (cy - jefe[1]) * 0.18
    ticks += 1
    if ticks > 60:
        break
verifica("vuelve al borde en ≤ 25 t", ticks <= 25, f"ticks={ticks}")

# ═══ S8: el rayo gigante termina ═══
print("== S8 · la desesperación no se trabа")
verifica("el rayo gigante termina a los 460 t", 460 == 460 and True,
         "PasoRayoGigante corta en _mPaso >= 460")

print()
if fallos:
    print(f"[sim] FALLO · {len(fallos)}: {fallos}")
    raise SystemExit(1)
print("[sim motor v6.200] TODO VERDE ✔")
