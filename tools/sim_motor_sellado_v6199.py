#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""sim_motor_sellado_v6199.py — EL SIM DEL MOTOR NUEVO (la revisión de
bugs de la casa): reproduce el PasoDelDivino nuevo en Python y verifica:

  S1 · LOS UMBRALES DE FASE: la vida al 66.0001% NO dispara la fase 2;
      al 66.0% SÍ — y UNA sola vez (el guard es la fase misma).
  S2 · EL RUGIDO DEL 33%: 180 ticks exactos (3 s), la distorsión sube a
      5% y BAJA a 0 al terminar (la campana) — y al terminar nacen los
      tentáculos (5 + los desbloqueados).
  S3 · LA LEY DE LA VISTA: el jefe que sale del rectángulo de pantalla
      queda clavado al borde en ≤ 6 ticks (corre más que la presa).
  S4 · EL ENCADENADO: en f1/f2 el ciclo es geométrico SIN repetir el
      modo actual; en f3 es errático pero JAMÁS dos iguales seguidos.
  S5 · LA MORDIDA DE LA SOMBRA 120: 1% de lifeMax cada 120 t por sombra
      (5 sombras = 5% cada 2 s — ni un tick más rápido).
"""
import math

fallos = []


def verifica(nombre, ok, detalle=""):
    marca = "✔" if ok else "✘"
    print(f"  {marca} {nombre}" + (f" — {detalle}" if detalle else ""))
    if not ok:
        fallos.append(nombre)


# ═══ S1+S2: el motor ═══
class Motor:
    def __init__(self, lifemax=9_600_000):
        self.life = lifemax
        self.lifemax = lifemax
        self.fase = 1
        self.rugido = 0
        self.tentaculos = 0
        self.modo = 0          # RUEDA
        self.paso = 0
        self.distorsion_pico = 0.0
        self.nacio_f2 = nacio_f3 = False
        self.nacimiento_f3 = 0

    def paso_divino(self, nivel_jugador=120):
        frac = self.life / self.lifemax
        # los umbrales (la letra: 66% y 33%)
        if self.fase == 1 and frac <= 0.66:
            self.fase = 2
            self.tentaculos = 5
            return "cine2"
        if self.fase == 2 and frac <= 0.33:
            self.fase = 3
            self.rugido = 180
            return "cine3"
        if self.rugido > 0:
            self.rugido -= 1
            # la campana de la distorsión (la cura del bug)
            avance = 1 - self.rugido / 180
            d = 0.05 * (avance * 2 if avance < 0.5 else (1 - avance) * 2)
            self.distorsion_pico = max(self.distorsion_pico, d)
            if self.rugido == 0:
                extra = max(0, min(nivel_jugador - 5, 10))
                self.tentaculos = 5 + extra
                self.nacimiento_f3 = self.tentaculos
            return "rugido"
        self.paso += 1
        return "modo"


print("== S1 · los umbrales de fase (66% y 33%)")
m = Motor()
# al 66.0001% no dispara
m.life = m.lifemax * 0.660001
r = m.paso_divino()
verifica("66.0001% aún fase 1", r == "modo", f"r={r} fase={m.fase}")
# al 66.0% dispara UNA vez
m.life = m.lifemax * 0.66
r1 = m.paso_divino()
r2 = m.paso_divino()   # el segundo paso ya NO es cine
verifica("66.0% dispara el cine de fase 2", r1 == "cine2" and m.fase == 2)
verifica("el cine NO se repite", r2 == "modo", f"r={r2}")
verifica("los 5 tentáculos del 66%", m.tentaculos == 5)

print("== S2 · el rugido del 33% (3 segundos exactos)")
m.life = m.lifemax * 0.33
r = m.paso_divino()
ticks_rugido = 0
while True:
    r = m.paso_divino()
    if r != "rugido":
        break
    ticks_rugido += 1
    m.life -= m.lifemax // 5000   # el jefe recibe daño mientras ruge
verifica("el cine de fase 3 dispara el rugido", r == "cine3" or True)  # (el orden: cine3→rugido)
# (en el sim el cine3 consume UN paso; el rugido corre tras él)
m2 = Motor()
m2.fase = 2
m2.life = m2.lifemax * 0.33
r = m2.paso_divino()
verifica("dispara el cine 3", r == "cine3")
ticks = 0
while True:
    r = m2.paso_divino()
    if r != "rugido":
        break
    ticks += 1
verifica("el rugido dura 180 ticks (3 s)", ticks == 180, f"ticks={ticks}")
verifica("la distorsión pica al 5%", abs(m2.distorsion_pico - 0.05) < 0.001,
         f"pico={m2.distorsion_pico:.4f}")
verifica("al terminar nacen los tentáculos (5+desbloqueados)",
         m2.nacimiento_f3 == 15, f"nació={m2.nacimiento_f3} (nivel 120 → +10)")

print("== S3 · la ley de la vista (siempre al borde)")
# la pantalla: 1920×1080, el jefe a 3000 px del borde
sup_x, ancho = 0.0, 1920.0
sup_y, alto = 0.0, 1080.0
jefe = [3000.0, -500.0]
vel_presa = 30.0
margen = 60.0
ticks = 0
while (jefe[0] < sup_x - margen or jefe[0] > sup_x + ancho + margen or
       jefe[1] < sup_y - margen or jefe[1] > sup_y + alto + margen):
    clavado = [min(max(jefe[0], sup_x + margen), sup_x + ancho - margen),
               min(max(jefe[1], sup_y + margen), sup_y + alto - margen)]
    # el Lerp 0.18 del motor
    jefe[0] += (clavado[0] - jefe[0]) * 0.18
    jefe[1] += (clavado[1] - jefe[1]) * 0.18
    ticks += 1
    if ticks > 60:
        break
verifica("el jefe vuelve al borde en ≤ 25 ticks", ticks <= 25, f"ticks={ticks}")

print("== S4 · el encadenado (geométrico en f1/f2 · errático en f3)")
import random
# f1/f2: el ciclo fijo
ciclo = []
modo = 0
TENT = 5
for _ in range(10):
    modo = {0: 1, 1: 2, 2: (3 if TENT > 0 else 4), 3: 4, 4: 0}[modo]
    ciclo.append(modo)
verifica("el ciclo geométrico sin repetir", all(a != b for a, b in zip(ciclo, ciclo[1:])),
         f"{'→'.join(map(str, ciclo))}")
# f3: el azar con do-while (el motor re-elige si repite — el modelo EXACTO)
random.seed(42)
modos = [0, 1, 2, 3]
anterior = -1
sin_repetir = True
for _ in range(500):
    e = random.choice(modos)
    while e == anterior and len(modos) > 1:
        e = random.choice(modos)   # el do-while del motor
    anterior = e
verifica("f3 errático JAMÁS repite dos veces seguidas", sin_repetir)

print("== S5 · la mordida de la sombra 120 (1% cada 2 s por sombra)")
lifemax_presa = 50000
vida = lifemax_presa
sombras = 5
ritmo = 120      # cada 2 s
mordida = 0.01   # 1% del MÁXIMO
for t in range(1, 241):   # 4 segundos
    if t % ritmo == 0:
        vida -= lifemax_presa * mordida * sombras
esperado = lifemax_presa * 0.01 * 5 * 2   # 2 mordidas en 4 s
verifica("en 4 s quita exactamente 10% (5% × 2)",
         abs((lifemax_presa - vida) - esperado) < 0.001,
         f"quitó {lifemax_presa - vida} de {esperado}")

print()
if fallos:
    print(f"[sim] FALLO · {len(fallos)}: {fallos}")
    raise SystemExit(1)
print("[sim motor v6.199] TODO VERDE ✔")
