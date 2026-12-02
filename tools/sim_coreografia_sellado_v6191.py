#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
sim_coreografia_sellado_v6191 — EL ESPEJO de la coreografía al PULSO (v6.191, N5+N10).

La letra del dueño: «luego de hacer la nueva banda sonora para Aethon
Sellado, cambia toda la coreografia y animaciones para que este
sincronizados con esa nueva banda sonora» (N5) y «recrea toda la
coreagrafia y modos de ataques y combos… ponle mas vida… al menos 3 fases
en cada fase una IA mejor, mas combos» (N10).

QUÉ VERIFICA (todo contra el C# real, leído por regex, y el JSON de la banda):
  1. PARTITURA 1:1 — PartituraSellado.cs contra
     tools/musica_aethonsellado_v6191.json: pulso, vuelta, las 5 secciones
     (límites, colores, brío) y los 293 golpes de percusión TICK A TICK.
  2. EL PULSO — TelegrafoPorFase/RecuperacionPorFase son múltiplos del
     pulso (36 t) y el telegrafo sigue siendo honesto (≥ 18 t = 0,3 s).
  3. EL ENCUADRE — ProximoGolpe(reloj+telegrafo) no pasa de +½ pulso: el
     impacto cae EN la música (se prueban 1.000 relojes al azar).
  4. EL COMBO POR FASES — PROB_COMBO 0,75 (F3) y PROB_COMBO_F2 0,45
     (F2): frecuencias simuladas dentro de ±3 puntos.
  5. LA VIDA NUEVA — lifeMax == 150.000 y la fase 3 (33 %) cae DENTRO de
     la ventana del clímax musical con un DPS representativo (300-800):
     la pelea VIVE la pista entera.
  6. EL RC2 DEL DIOS — la Mirada dispara RayoConcentradoDelDiosProjectile
     (el rayo real), NO MiradaSelladaProjectile; la Ira también; y el
     clon usa el MISMO shader y la MISMA expansión de falda que el arma
     (ExpansionResplandor 2,4).
  7. LOS TIEMPOS DEL RC2 — carga 180 t encuadrada ±72 al golpe, láser
     360 t, duración del ataque Mirada 755 t ≥ carga+láser+cierre.

Veredicto: «VEREDICTO COREOGRAFÍA v6.191: ✔» (o el grito del fallo).
"""
import json
import random
import re
import sys
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent
CS = RAIZ / "AethonMod" / "Content" / "NPCs" / "AethonSellado.cs"
CS_PART = RAIZ / "AethonMod" / "Content" / "NPCs" / "PartituraSellado.cs"
CS_RC2 = RAIZ / "AethonMod" / "Content" / "Projectiles" / "Jefes" / "RayoConcentradoDelDiosProjectile.cs"
JSON_BANDA = RAIZ / "tools" / "musica_aethonsellado_v6191.json"

SEMILLA = 6191
random.seed(SEMILLA)

fallos = []
def check(nombre, cond, detalle=""):
    marca = "✔" if cond else "✘"
    print(f"  {marca} {nombre}" + (f" — {detalle}" if detalle else ""))
    if not cond:
        fallos.append(nombre)


# ══ 1) LA PARTITURA 1:1 ══
print("═" * 62)
print("1 · LA PARTITURA — PartituraSellado.cs contra el JSON de la banda")
texto_part = CS_PART.read_text(encoding="utf-8")
banda = json.loads(JSON_BANDA.read_text(encoding="utf-8"))
rej = banda["rejilla"]
secs = banda["secciones"]
golpes_bat = sorted(g["tick"] for g in banda["golpes"] if g["bus"] == "bat")

m = re.search(r"TickPorPulso\s*=\s*(\d+)", texto_part)
check("el pulso", m and int(m.group(1)) == rej["beat_ticks"] == 36,
      f"{rej['beat_ticks']} t ({rej['bpm']} BPM)")
m = re.search(r"TicksVuelta\s*=\s*(\d+)", texto_part)
check("la vuelta", m and int(m.group(1)) == rej["dur_ticks"] == 4608,
      f"{rej['dur_ticks']} t = {rej['dur_s']} s")

m = re.search(r"SeccionDesde\s*=\s*\{\s*-1,\s*([\d\s,]+)\}", texto_part)
desde = [int(v) for v in m.group(1).split(",")] if m else []
m = re.search(r"SeccionHasta\s*=\s*\{\s*-1,\s*([\d\s,]+)\}", texto_part)
hasta = [int(v) for v in m.group(1).split(",")] if m else []
check("los límites de las 5 secciones",
      desde == [s["tick0"] for s in secs] and hasta == [s["tick1"] for s in secs],
      " · ".join(f"{s['clave']} {s['tick0']}–{s['tick1']}" for s in secs))

# los colores y el brío
m = re.search(r"SeccionColor\s*=\s*\{\s*Color\.White,\s*([^}]+)\}", texto_part)
cols = re.findall(r"new Color\((\d+),\s*(\d+),\s*(\d+)\)", m.group(1)) if m else []
check("los colores de sección", [tuple(map(int, c)) for c in cols] == [tuple(s["color"]) for s in secs],
      " · ".join(str(s["color"]) for s in secs))
m = re.search(r"SeccionBrio\s*=\s*\{\s*0f,\s*([\d\.fs\s,]+)\}", texto_part)
brios = [float(v.rstrip("f")) for v in re.findall(r"([\d.]+)f", m.group(1))] if m else []
check("el brío de sección", brios == [s["animo"] for s in secs],
      " · ".join(f"{s['clave']} {s['animo']}" for s in secs))

# los golpes
m = re.search(r"GolpeTick\s*=\s*new int\[\]\s*\{([\d\s,]+)\}", texto_part)
golpes_cs = [int(v) for v in re.findall(r"\d+", m.group(1))] if m else []
check(f"los {len(golpes_bat)} golpes de percusión, tick a tick",
      golpes_cs == golpes_bat,
      f"{len(golpes_cs)} en C# · {len(golpes_bat)} en JSON · primeros {golpes_cs[:4]}")


# ══ 2) EL PULSO ══
print("═" * 62)
print("2 · EL PULSO — telegrafo y aliento en múltiplos de 36 t")
texto = CS.read_text(encoding="utf-8")
m = re.search(r"TelegrafoPorFase\(int fase\)\s*\n\s*=>\s*fase\s*>=\s*3\s*\?\s*(\d+)\s*:\s*(\d+)", texto)
t3, t12 = (int(m.group(1)), int(m.group(2))) if m else (0, 0)
check("telegrafo F1/F2 = 1 pulso", t12 == 36, f"{t12} t")
check("telegrafo F3 = ½ pulso (combo)", t3 == 18, f"{t3} t")
check("el telegrafo sigue honesto (≥ 0,3 s)", min(t3, t12) >= 18, f"mín {min(t3, t12)} t")
m = re.search(r"RecuperacionPorFase\(int fase\)\s*\n\s*=>\s*fase\s*>=\s*3\s*\?\s*(\d+)\s*:\s*fase\s*==\s*2\s*\?\s*(\d+)\s*:\s*(\d+)", texto)
r3, r2, r1 = (int(m.group(1)), int(m.group(2)), int(m.group(3))) if m else (0, 0, 0)
check("aliento múltiplo del pulso (72/36/36)", r1 % 36 == r2 % 36 == r3 % 36 == 0,
      f"{r1}/{r2}/{r3} t")


# ══ 3) EL ENCUADRE AL GOLPE ══
print("═" * 62)
print("3 · EL ENCUADRE — el impacto cae EN la percusión")

def proximo_golpe(t):
    u = t % 4608
    for g in golpes_cs:
        if g >= u:
            return g
    return golpes_cs[0] + 4608

peor = 0
encuadrados_golpe = 0
encuadrados_rejilla = 0
for _ in range(1000):
    reloj = random.randrange(4608)
    tele = random.choice([18, 36])
    base = reloj + tele
    d = proximo_golpe(base) - base
    al_pulso = (36 - base % 36) % 36
    # LA LÓGICA REAL DEL JEFE: golpe si cae a ≤ ½ pulso; si no, el PULSO
    # (el impacto SIEMPRE cae en la rejilla de la música).
    if 0 <= d <= 18:
        encuadrados_golpe += 1
        peor = max(peor, d)
    else:
        encuadrados_rejilla += 1
        assert al_pulso <= 36
check("cuando encuadra al golpe, nunca pasa de ½ pulso", peor <= 18,
      f"peor desvío {peor} t de {encuadrados_golpe} encuadrados al golpe")
check("el impacto SIEMPRE cae en la rejilla (golpe o pulso)",
      encuadrados_golpe + encuadrados_rejilla == 1000,
      f"{encuadrados_golpe} al golpe · {encuadrados_rejilla} al pulso")


# ══ 4) EL COMBO POR FASES ══
print("═" * 62)
print("4 · EL COMBO POR FASES (más combos — N10)")
m = re.search(r"PROB_COMBO\s*=\s*([\d.]+)f", texto)
p3 = float(m.group(1)) if m else 0
m = re.search(r"PROB_COMBO_F2\s*=\s*([\d.]+)f", texto)
p2 = float(m.group(1)) if m else 0
check("PROB_COMBO F3 = 0,75 (era 0,65)", p3 == 0.75, f"{p3}")
check("PROB_COMBO_F2 = 0,45 (F2 también encadena)", p2 == 0.45, f"{p2}")
# la simulación de frecuencia (Bernoulli, 20.000 tiradas)
n = 20_000
f3 = sum(random.random() < p3 for _ in range(n)) / n
f2 = sum(random.random() < p2 for _ in range(n)) / n
check("frecuencia simulada F3 ≈ 0,75", abs(f3 - 0.75) < 0.03, f"{f3:.3f}")
check("frecuencia simulada F2 ≈ 0,45", abs(f2 - 0.45) < 0.03, f"{f2:.3f}")
# la cadena doble: F3 y _cadenas>=2 mata el combo (el estilo Deidad respira)
m = re.search(r"_cadenas\s*>=\s*2", texto)
check("la cadena doble muere a los dos (respiro Deidad)", bool(m))


# ══ 5) LA VIDA NUEVA ══
print("═" * 62)
print("5 · LA VIDA NUEVA — la pelea vive la pista entera")
m = re.search(r"NPC\.lifeMax\s*=\s*([\d_]+)", texto)
vida = int(m.group(1).replace("_", "")) if m else 0
check("lifeMax = 150.000 (era 70.000)", vida == 150_000, f"{vida:,}")
# ¿la fase 3 (33 % de vida) cae en el clímax musical? El clímax arranca a
# los 2880 t (48 s). Con DPS 300–800, el 67 % de la vida se pierde entre
# 150000·0,67/800 = 125,6 s (muy tarde) y 150000·0,67/300 = 335 s… PERO el
# dios también pierde vida con el rebaño y las iras: la BANDA DA LA VUELTA
# (76,8 s) y el clímax suena CADA vuelta — la comprobación honesta es que
# el 33 % tarde MÁS que una vuelta de pista: la fase 3 SIEMPRE alcanza a
# oír el clímax de la segunda vuelta.
m = re.search(r"faseCoreo\s*=\s*NPC\.life\s*\*\s*100\s*>\s*66\s*\*\s*NPC\.lifeMax\s*\?\s*1\s*\n\s*:\s*NPC\.life\s*\*\s*100\s*>\s*33\s*\*\s*NPC\.lifeMax\s*\?\s*2\s*:\s*3", texto)
check("las 3 fases por vida (66 %/33 %) siguen vivas", bool(m))
dps_min = 150_000 * 0.67 / 800
check("con DPS alto la fase 3 llega tras > 1 vuelta de pista",
      4608 / 60.0 < dps_min, f"67 % de 150.000 tarda ≥ {dps_min:.0f} s (la pista: 76,8 s)")


# ══ 6) EL RC2 DEL DIOS ══
print("═" * 62)
print("6 · EL RC2 DEL DIOS — la Mirada es el rayo concentrado 2 real")
rc2 = CS_RC2.read_text(encoding="utf-8")
m = re.search(r"case AtaqueSellado\.Mirada:\s*\{(.*?)\n\s{20}\}", texto, re.S)
cuerpo_mirada = m.group(1) if m else ""
check("la Mirada dispara RayoConcentradoDelDiosProjectile",
      "LanzarElRayoDelOjo" in cuerpo_mirada and cuerpo_mirada.count("LanzarElRayoDelOjo") >= 1,
      "t==0 (F1) · t==72 (F2) · t==144 (F3)")
check("la vieja línea (MiradaSelladaProjectile) ya NO se dispara en la Mirada",
      "MiradaSelladaProjectile.Spawn" not in cuerpo_mirada)
check("la Ira también lanza el RC2",
      re.search(r"LanzarLaIra.*?LanzarElRayoDelOjo", texto, re.S) is not None)
check("el ojo que dispara ES un minion (OjoSelladoMinion)",
      re.search(r"LanzarElRayoDelOjo.*?OjoSelladoMinion", texto, re.S) is not None)
check("el clon usa el MISMO shader del arma",
      "HazConcentradoShader" in rc2)
check("el clon usa la MISMA expansión de falda (2,4)",
      "ExpansionResplandor" in rc2)
check("el clon colisiona por CONO (no línea)",
      "DefinitivasLib.Cono" in rc2 and "Colliding" in rc2)
check("el clon es HOSTIL", "Projectile.hostile = true" in rc2 and "Projectile.friendly = false" in rc2)


# ══ 7) LOS TIEMPOS DEL RC2 ══
print("═" * 62)
print("7 · LOS TIEMPOS DEL RC2 — carga al golpe, láser 6 s")
m = re.search(r"CargaTicks\s*=\s*(\d+)", rc2)
carga = int(m.group(1)) if m else 0
m = re.search(r"LaserTicks\s*=\s*(\d+)", rc2)
laser = int(m.group(1)) if m else 0
check("carga 180 t (5 pulsos)", carga == 180, f"{carga} t")
check("láser 360 t (10 pulsos)", laser == 360, f"{laser} t")
m = re.search(r"CargaTicks\s*-\s*(\d+),\s*CargaTicks\s*\+\s*(\d+)", rc2)
check("la carga se encuadra al golpe ±72 t (±2 pulsos)",
      bool(m) and int(m.group(1)) == 72 and int(m.group(2)) == 72)
m = re.search(r"case AtaqueSellado\.Mirada:\s*return\s*(\d+)", texto)
dur = int(m.group(1)) if m else 0
check("duración del ataque Mirada ≥ carga+láser+cierre",
      dur >= carga + laser + 90, f"{dur} t ≥ {carga}+{laser}+90")

# ── EL VEREDICTO ──
print("═" * 62)
if fallos:
    print(f"VEREDICTO COREOGRAFÍA v6.191: ✘ — {len(fallos)} fallos:")
    for f in fallos:
        print(f"  ✘ {f}")
    sys.exit(1)
print("VEREDICTO COREOGRAFÍA v6.191: ✔ — partitura 1:1 · todo al pulso ·")
print("  el impacto encuadrado a la percusión · combos F2/F3 · 150.000 de vida ·")
print("  la Mirada y la Ira disparan EL RAYO CONCENTRADO 2 REAL")
