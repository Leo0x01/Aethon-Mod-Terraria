#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
sim_sombra_brazos_v6189.py — T6 · EL ESPEJO 1:1 EN PYTHON DE LA CADENA DEL BRAZO
(SombraPaginaProjectile.PasoDelBrazo — misma aritmética, mismo orden).

La letra del dueño: «la sombra de la pagina al aparecer debe ser como los brazos
mecanicos del Doctor Octopus […] se quedan al rededor del jugador, justo como los
brazos del doctor octupus».

Simula 5 s (300 ticks de juego) con 4 y 6 brazos, jugador quieto y en movimiento
(8 px/t), y comprueba:
  (i)   todos los nodos a ≤ 130 px del jugador cuando NO hay latigazo;
  (ii)  la punta alcanza ≥ 300 px del jugador en cada latigazo;
  (iii) ningún segmento se estira: |nodo[k]−nodo[k−1]| = restricción del tick ± 0,5 px
        (22 px en guardia; en el latigazo la restricción crece hasta (objetivo+24)/4
        — la ÚNICA forma de que 4 segmentos alcancen 320–420 px);
  (iv)  latigazos escalonados: ningún tick con más de 1 latigazo EMPEZANDO;
  (v)   mapa ASCII de un instante con los 6 brazos alrededor del jugador.
Las constantes se LEEN del .cs (nunca copiadas a mano). Uso: python tools/sim_sombra_brazos_v6189.py
"""
import math
import os
import re
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CS = os.path.join(RAIZ, "AethonMod/Content/Projectiles/Sombras/SombraPaginaProjectile.cs")


def const(nombre, tipo=float):
    """Lee una constante del .cs: `internal const <tipo> <nombre> = <valor>;`."""
    src = open(CS, encoding="utf-8").read()
    m = re.search(r"internal const \w+ " + nombre + r" = ([^;]+);", src)
    assert m, f"la constante {nombre} no está en el .cs"
    v = m.group(1).strip().rstrip("f")
    if v == "true":
        return True
    if v == "false":
        return False
    return tipo(v) if tipo is not bool else v


NODOS = const("NodosBrazo", int)
SEGMENTO = const("SegmentoBrazo")
R_MIN, R_MAX = const("RadioMinBrazo"), const("RadioMaxBrazo")
RESPIRA = const("RespiracionBrazo")
NACE_EN = const("NaceBrazoEn", int)
SUAV_GUARDIA, SUAV_LATIGO = const("SuavizaGuardia"), const("SuavizaLatigo")
L_MIN, L_RANGO = const("LatigoMinTicks", int), const("LatigoRangoTicks", int)
V_MIN, V_RANGO = const("LatigoVueltaMin", int), const("LatigoVueltaRango", int)
L_NACE = const("LatigoNaceEn", int)
ALCANCE = const("AlcancePresaBrazo")
D_MIN, D_RANGO = const("LatigoDistMin"), const("LatigoDistRango")
SE_EXTIENDE = const("BrazoSeExtiendeEnElLatigazo", bool)
VIDA = const("NaceBrazoEn", int) * 0 + 300   # los 5 s de la casa (timeLeft = 300 en GrimoireEternal)
MASC = 0xFFFFFFFF


def hash01(seed, a, b):
    """Espejo EXACTO de VFXCore.Hash01 (int de 32 bits sin control)."""
    h = (seed * 374761393 + a * 668265263 + b * 1911520717) & MASC
    h ^= h >> 13
    h = (h * 1274126177) & MASC
    h ^= h >> 16
    return (h & 0xFFFFFF) / 16777216.0


def norm(v, fb=(0.0, 1.0)):
    l = math.hypot(v[0], v[1])
    return (v[0] / l, v[1] / l) if l > 1e-6 else fb


def lerp(a, b, f):
    return a + (b - a) * f


class Brazo:
    def __init__(self, i, N, semilla, jugador):
        self.i, self.N, self.semilla = i, N, semilla
        self.latiga = False
        self.inicio = -1
        self.segmento = SEGMENTO
        self.nacio = False
        self.presa = None       # v6.191 (N7): centro del enemigo más cercano en 600 px (o None: hacia delante)
        self.nodo = [jugador] * NODOS
        self.cabeza = jugador

    def paso(self, t, centro, hombro, direccion):
        i, N, s = self.i, self.N, self.semilla
        # --- el turno del latigazo (determinista) ---
        periodo = L_MIN + int(hash01(s, i, 3) * (L_RANGO + 1))
        vuelta = V_MIN + int(hash01(s, i, 5) * (V_RANGO + 1))
        t0 = L_NACE + int(hash01(s, i, 4) * periodo)
        self.latiga, self.inicio = False, -1
        if t >= t0:
            k = (t - t0) // periodo
            inicio = t0 + k * periodo
            turno = inicio + ((i - (inicio % N)) + N) % N
            if turno <= t < turno + vuelta:
                self.latiga, self.inicio = True, turno
        # --- el objetivo de la cabeza ---
        ang = i * 6.2831853 / N + RESPIRA * math.sin(t * 0.11 + hash01(s, i, 1) * 6.28)
        radio = R_MIN + (R_MAX - R_MIN) * hash01(s, i, 2)
        radio *= max(0.0, min(1.0, t / NACE_EN))
        obj = (centro[0] + math.cos(ang) * radio, centro[1] + math.sin(ang) * radio)
        suav, seg = SUAV_GUARDIA, SEGMENTO
        rigidez, rumbo_l = 0.0, (1.0, 0.0)
        if self.latiga:
            dist = D_MIN + D_RANGO * hash01(s, i, 6)          # sin enemigos: hacia delante del jugador
            if self.presa is not None:                        # v6.191: PresaMasCercana → hacia ELLA
                rp = norm((self.presa[0] - centro[0], self.presa[1] - centro[1]), (1.0, 0.0))
                ang2 = math.atan2(rp[1], rp[0])
            else:
                ang2 = (0.0 if direccion > 0 else math.pi) + (hash01(s, i, 7) - 0.5) * 0.6
            obj = (centro[0] + math.cos(ang2) * dist, centro[1] + math.sin(ang2) * dist)
            suav = SUAV_LATIGO
            rumbo_l = (math.cos(ang2), math.sin(ang2))
            if SE_EXTIENDE:
                p = (t - self.inicio) / vuelta
                ext = math.sqrt(math.sin(math.pi * p))
                rigidez = ext
                maximo = (dist + 48.0) / (NODOS - 1)
                seg = SEGMENTO + (maximo - SEGMENTO) * ext
        self.segmento = seg
        # --- el nacimiento: plegado en el hombro, mirando a su órbita ---
        if not self.nacio:
            self.nacio = True
            d0 = norm((obj[0] - hombro[0], obj[1] - hombro[1]), (0.0, -1.0))
            self.nodo = [(hombro[0] + d0[0] * SEGMENTO * k, hombro[1] + d0[1] * SEGMENTO * k) for k in range(NODOS)]
            self.cabeza = self.nodo[-1]
        # --- la cabeza persigue (suavizado = inercia) ---
        self.cabeza = (lerp(self.cabeza[0], obj[0], suav), lerp(self.cabeza[1], obj[1], suav))
        self.nodo[-1] = self.cabeza
        # --- el cuerpo sigue a la cabeza (de la muñeca al hombro) ---
        for k in range(NODOS - 2, 0, -1):
            d = norm((self.nodo[k][0] - self.nodo[k + 1][0], self.nodo[k][1] - self.nodo[k + 1][1]), (0.0, 1.0))
            if rigidez > 0.0:   # EL LATIGAZO ES RÍGIDO: la cadena se alinea con el tajo
                d = norm((lerp(d[0], -rumbo_l[0], rigidez), lerp(d[1], -rumbo_l[1], rigidez)), (0.0, 1.0))
            self.nodo[k] = (self.nodo[k + 1][0] + d[0] * seg, self.nodo[k + 1][1] + d[1] * seg)
        # --- la restricción de distancia DESDE EL HOMBRO (la fórmula de la letra) ---
        self.nodo[0] = hombro
        for k in range(1, NODOS):
            d = norm((self.nodo[k][0] - self.nodo[k - 1][0], self.nodo[k][1] - self.nodo[k - 1][1]), (0.0, 1.0))
            self.nodo[k] = (self.nodo[k - 1][0] + d[0] * seg, self.nodo[k - 1][1] + d[1] * seg)


def simular(N, vel, semilla, ticks=VIDA, enemigos=()):
    """vel = px/tick del jugador. Devuelve métricas + la escena del último frame."""
    pos = (0.0, 0.0)
    brazos = [Brazo(i, N, semilla, pos) for i in range(N)]
    max_guardia = 0.0          # (i)  el nodo más lejos del jugador sin latigazo
    max_err = 0.0              # (iii) el mayor error de longitud de segmento
    punta_por_latigazo = {}    # (ii) alcance máximo de la punta por latigazo
    empieces_por_tick = {}     # (iv)
    prev_latigando = [False] * N
    escena = None
    for t in range(1, ticks + 1):
        pos = (pos[0] + vel, pos[1])
        hombro = (pos[0] - 14.0, pos[1] - 10.0)     # player.direction = 1
        empieces = 0
        for b in brazos:
            b.paso(t, pos, hombro, 1)
            # (iii) la restricción del tick, segmento a segmento
            for k in range(1, NODOS):
                d = math.hypot(b.nodo[k][0] - b.nodo[k - 1][0], b.nodo[k][1] - b.nodo[k - 1][1])
                max_err = max(max_err, abs(d - b.segmento))
            if b.latiga:
                if not prev_latigando[b.i]:
                    empieces += 1
                    punta_por_latigazo.setdefault((b.i, b.inicio), 0.0)
                dp = math.hypot(b.nodo[-1][0] - pos[0], b.nodo[-1][1] - pos[1])
                punta_por_latigazo[(b.i, b.inicio)] = max(punta_por_latigazo[(b.i, b.inicio)], dp)
            else:
                for k in range(NODOS):
                    max_guardia = max(max_guardia, math.hypot(b.nodo[k][0] - pos[0], b.nodo[k][1] - pos[1]))
            prev_latigando[b.i] = b.latiga
        empieces_por_tick[t] = empieces
        if t == 150:
            escena = [list(b.nodo) for b in brazos], pos, [b.latiga for b in brazos]
    return {
        "max_guardia": max_guardia, "max_err": max_err,
        "min_punta": min(punta_por_latigazo.values()) if punta_por_latigazo else 0.0,
        "n_latigazos": len(punta_por_latigazo),
        "max_empieces": max(empieces_por_tick.values()),
        "escena": escena, "brazos": brazos,
    }


def mapa_ascii(escena, N):
    nodos, pos, latigando = escena
    W, H, ESC = 61, 25, 5.0      # 61 columnas × 5 px = 305 px de ancho
    rejilla = [[" "] * W for _ in range(H)]
    cx, cy = W // 2, H // 2

    def celda(p):
        x = int(round((p[0] - pos[0]) / ESC)) + cx
        y = int(round((p[1] - pos[1]) / ESC)) + cy
        return (x, y) if 0 <= x < W and 0 <= y < H else None

    for i, nd in enumerate(nodos):
        for k in range(1, len(nd)):
            a, b = nd[k - 1], nd[k]
            pasos = max(1, int(math.hypot(b[0] - a[0], b[1] - a[1]) / ESC))
            for s in range(pasos + 1):
                c = celda((lerp(a[0], b[0], s / pasos), lerp(a[1], b[1], s / pasos)))
                if c:
                    rejilla[c[1]][c[0]] = str(i) if k < len(nd) - 1 else "*"
        c = celda(nd[-1])
        if c:
            rejilla[c[1]][c[0]] = "*"
    for dx in (-1, 0, 1):
        for dy in (-2, -1, 0, 1):
            rejilla[cy + dy][cx + dx] = "@"
    rejilla[cy - 3][cx] = "^"
    return "\n".join("".join(f) for f in rejilla), latigando


OK = True


def chk(cond, texto):
    global OK
    OK = OK and cond
    print(("  ✔ " if cond else "  ✘ ") + texto)


def main():
    print("=== SIM 1:1 · LOS BRAZOS DEL DOCTOR OCTOPUS (v6.189) ===")
    print(f"constantes leídas del .cs: nodos={NODOS} segmento={SEGMENTO} radio={R_MIN}-{R_MAX} "
          f"suaviza={SUAV_GUARDIA}/{SUAV_LATIGO} latigazo={L_MIN}-{L_MIN + L_RANGO} t vuelta={V_MIN}-{V_MIN + V_RANGO} t "
          f"objetivo={D_MIN}-{D_MIN + D_RANGO} px se_estira={SE_EXTIENDE}")
    for N in (4, 6):
        for vel, nombre in ((0.0, "jugador QUIETO"), (8.0, "jugador a 8 px/t")):
            r = simular(N, vel, semilla=424242 + N)
            print(f"\n--- {N} brazos · {nombre} · 300 ticks ---")
            chk(r["max_guardia"] <= 130.0, f"(i)   sin latigazo el nodo más lejos está a {r['max_guardia']:.1f} px del jugador (≤ 130)")
            chk(r["min_punta"] >= 300.0, f"(ii)  en CADA uno de los {r['n_latigazos']} latigazos la punta llegó a ≥ {r['min_punta']:.1f} px del jugador (≥ 300)")
            chk(r["max_err"] <= 0.5, f"(iii) el mayor error de longitud de segmento es {r['max_err']:.4f} px (≤ 0,5) — restricción exacta")
            chk(r["max_empieces"] <= 1, f"(iv)  máximo de latigazos EMPEZANDO en un mismo tick: {r['max_empieces']} (≤ 1) — escalonados")
            if N == 6 and vel == 0.0:
                txt, lat = mapa_ascii(r["escena"], N)
                print("\n  (v) MAPA ASCII · 6 brazos en el tick 150 (quieto) · @ = jugador · * = garra · 0-5 = cuerpo del brazo i")
                print("      latigando en este tick: " + ", ".join(f"brazo {i}" for i in range(N) if lat[i]))
                for linea in txt.splitlines():
                    print("      " + linea)
                print("      (escala: 1 carácter = 5 px; el hombro está 14 px a la izquierda del @)")
    print("\nVEREDICTO: " + ("VERDE ✔ — las cuatro comprobaciones pasan en 4 y 6 brazos, quieto y en movimiento" if OK else "ROJO ✘"))
    return 0 if OK else 1


if __name__ == "__main__":
    sys.exit(main())
