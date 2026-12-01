#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# sim_solcoronado_v6189.py — EL SIMULADOR DE LA CORONA DEL SOL CORONADO (v6.189).
#
# La letra: «eso seria una bruma detras del sol con una turbulencia suave y muy
# concentrada». Este sim es el ESPEJO en Python de la geometría de la corona:
# lee las constantes REALES del SolCoronadoProjectile.cs (por regex) y porta bit
# a bit el VFXCore.Hash01 de la casa, para medir — antes de que el sol llegue al
# juego — lo que el ojo debe ver:
#   (i)   por CENTROS: cada nube queda entre 1,0 R y 1,6 R del centro (pegada al limbo);
#   (ii)  el brillo integrado de la corona (Σ alfa_i·radio_i²) ≤ 45 % del brillo del
#         cuerpo (1,0·Radio²) — la bruma queda DETRÁS, como fondo, sin opacar al sol;
#   (iii) los arcos (protuberancias) no pasan de 2,0 R;
#   (iv)  cada lazo dura entre 2 y 4 s.
# 2000 instantes de t × 50 semillas. Salida 0 = todo en verde.
#   python3 tools/sim_solcoronado_v6189.py
import math
import os
import re
import sys

import numpy as np

AQUI = os.path.dirname(os.path.abspath(__file__))
CS = os.path.join(AQUI, "..", "AethonMod", "Content", "Projectiles", "Cosmic", "SolCoronadoProjectile.cs")
INSTANTES = 2000
SEMILLAS = 50
T_MAX = 120.0        # segundos: cubre de sobra los períodos de 1,5–3 s y las vidas de 2–4 s
LIMITE_BRILLO = 0.45
LIMITE_ARCO = 2.0


def hash01(seed, a, b):
    """EL Hash01 de VFXCore, bit a bit (uint32 con desbordamiento, dos mezclas xor-shift-multiply)."""
    h = (seed * 374761393 + a * 668265263 + b * 1911520717) & 0xFFFFFFFF
    h ^= h >> 13
    h = (h * 1274126177) & 0xFFFFFFFF
    h ^= h >> 16
    return (h & 0xFFFFFF) / 16777216.0


def lerp(a, b, t):
    return a + (b - a) * t


def leer_constantes(ruta_cs):
    """Las `public const` numéricas REALES del .cs → {nombre: valor}."""
    with open(ruta_cs, encoding="utf-8") as f:
        s = f.read()
    # SOLO la clase del sol: la nova vive en el mismo archivo con SU Radio y SU Vida
    s = s.split("public class SolCoronadoNovaProjectile")[0]
    nombres_deseados = {
        "Radio", "Vida", "NubesCorona", "NubeRadioMin", "NubeRadioMax", "NubeDistMin", "NubeDistMax",
        "NubeAlfaMin", "NubeAlfaMax", "NubePeriodoMin", "NubePeriodoMax", "NubeGiroMin", "NubeGiroMax",
        "Arcos", "ArcoAlturaMin", "ArcoAlturaMax", "ArcoVidaMin", "ArcoVidaMax",
    }
    sal = {}
    for m in re.finditer(r"public\s+const\s+(?:float|int)\s+(\w+)\s*=\s*([-+0-9.eEf]+)\s*;", s):
        nombre = m.group(1)
        if nombre in nombres_deseados:
            sal[nombre] = float(m.group(2).rstrip("fF"))
    faltan = sorted(nombres_deseados - set(sal))
    if faltan:
        raise KeyError("constantes no encontradas en %s: %s" % (ruta_cs, faltan))
    return sal


def simular_corona(K, semillas):
    """El ESPEJO de DibujarCorona: devuelve (distancias/R, brillo por instante, máximos por nube)."""
    R = K["Radio"]
    N = int(K["NubesCorona"])
    t = np.linspace(0.0, T_MAX, INSTANTES)
    dist_min, dist_max = np.inf, -np.inf
    brillo_max, brillo_suma, brillo_n = -np.inf, 0.0, 0
    for seed in semillas:
        brillo = np.zeros(INSTANTES)
        for i in range(N):
            giro = lerp(K["NubeGiroMin"], K["NubeGiroMax"], hash01(seed, i, 4))
            periodo = lerp(K["NubePeriodoMin"], K["NubePeriodoMax"], hash01(seed, i, 5))
            fase = hash01(seed, i, 1) * 2.0 * math.pi
            ang = i / N * 2.0 * math.pi + giro * t + 0.25 * np.sin(2.0 * math.pi * t / periodo + fase)
            dist = lerp(K["NubeDistMin"], K["NubeDistMax"], hash01(seed, i, 2)) * R
            radio = lerp(K["NubeRadioMin"], K["NubeRadioMax"], hash01(seed, i, 3)) * R
            alfa = lerp(K["NubeAlfaMin"], K["NubeAlfaMax"], 0.5 + 0.5 * np.sin(2.0 * math.pi * t / periodo + fase))
            # (i) por CENTROS: el ángulo no cambia el radio → la distancia es la del limbo
            centro = np.hypot(np.cos(ang) * dist, np.sin(ang) * dist) / R
            dist_min = min(dist_min, float(centro.min()))
            dist_max = max(dist_max, float(centro.max()))
            # (ii) el brillo integrado: Σ alfa_i · radio_i² (en unidades de R²)
            brillo += alfa * (radio / R) ** 2
        brillo_max = max(brillo_max, float(brillo.max()))
        brillo_suma += float(brillo.mean())
        brillo_n += 1
    return dist_min, dist_max, brillo_max, brillo_suma / brillo_n


def simular_arcos(K, semillas):
    """El ESPEJO de DibujarArcos: (alcance máximo/R, vidas mín y máx)."""
    R = K["Radio"]
    N = int(K["Arcos"])
    alcance_max, vida_min, vida_max = -np.inf, np.inf, -np.inf
    s = np.linspace(0.0, 1.0, 2001)
    phi = np.pi * s
    for seed in semillas:
        for i in range(N):
            vida = lerp(K["ArcoVidaMin"], K["ArcoVidaMax"], hash01(seed, i, 7))
            altura = lerp(K["ArcoAlturaMin"], K["ArcoAlturaMax"], hash01(seed, i, 8)) * R
            separacion = math.radians(lerp(40.0, 70.0, hash01(seed, i, 9)))
            ancho = lerp(1.5, 2.5, hash01(seed, i, 10))
            # el lazo a su altura MÁXIMA (e = 1): pies sobre el limbo, apogeo en `altura`
            piesR = R * math.cos(separacion * 0.5)
            semi_cuerda = R * math.sin(separacion * 0.5)
            semi_menor = altura - piesR
            px = np.cos(phi) * semi_cuerda
            py = piesR + np.sin(phi) * semi_menor
            radio_puntos = np.hypot(px, py) + ancho * 0.5        # el peor caso: el punto + el semiancho del trazo
            alcance_max = max(alcance_max, float(radio_puntos.max()) / R)
            vida_min = min(vida_min, vida)
            vida_max = max(vida_max, vida)
    return alcance_max, vida_min, vida_max


def main():
    K = leer_constantes(CS)
    semillas = [(k * 1999 + 7) % 9973 + 1 for k in range(SEMILLAS)]
    print("CONSTANTES leídas de SolCoronadoProjectile.cs:")
    print("   Radio=%.0f · Vida=%d · Nubes=%d radio %.2f–%.2f R · dist %.2f–%.2f R · alfa %.2f–%.2f · período %.1f–%.1f s · giro %.2f–%.2f rad/s" % (
        K["Radio"], K["Vida"], K["NubesCorona"], K["NubeRadioMin"], K["NubeRadioMax"], K["NubeDistMin"], K["NubeDistMax"],
        K["NubeAlfaMin"], K["NubeAlfaMax"], K["NubePeriodoMin"], K["NubePeriodoMax"], K["NubeGiroMin"], K["NubeGiroMax"]))
    print("   Arcos=%d · altura %.1f–%.1f R · vida %.0f–%.0f s" % (K["Arcos"], K["ArcoAlturaMin"], K["ArcoAlturaMax"], K["ArcoVidaMin"], K["ArcoVidaMax"]))
    print("SIM: %d instantes de t (0–%.0f s) × %d semillas = %d medidas de corona" % (
        INSTANTES, T_MAX, SEMILLAS, INSTANTES * SEMILLAS))

    dist_min, dist_max, brillo_max, brillo_medio = simular_corona(K, semillas)
    alcance_max, vida_min, vida_max = simular_arcos(K, semillas)

    ok_i = 1.0 <= dist_min and dist_max <= 1.6
    ok_ii = brillo_max <= LIMITE_BRILLO
    ok_iii = alcance_max <= LIMITE_ARCO
    ok_iv = 2.0 <= vida_min and vida_max <= 4.0
    checks = [
        ("(i)  centros de las nubes", ok_i, "dist %.4f–%.4f R (límite 1,0–1,6 R)" % (dist_min, dist_max)),
        ("(ii) brillo de la corona", ok_ii, "máx %.1f %% · medio %.1f %% del cuerpo (límite 45 %%)" % (100 * brillo_max, 100 * brillo_medio)),
        ("(iii) alcance de los arcos", ok_iii, "máx %.3f R (límite 2,0 R)" % alcance_max),
        ("(iv) vida de cada lazo", ok_iv, "%.2f–%.2f s (límite 2–4 s)" % (vida_min, vida_max)),
    ]
    todo_ok = True
    for nombre, ok, detalle in checks:
        todo_ok = todo_ok and ok
        print("   %s %-26s %s" % ("✔" if ok else "✘", nombre, detalle))
    print("VEREDICTO CORONA: %s centros %.3f–%.3f R · brillo máx %.1f %% (medio %.1f %%) · arcos %.3f R · lazos %.1f–%.1f s" % (
        "✔" if todo_ok else "✘", dist_min, dist_max, 100 * brillo_max, 100 * brillo_medio, alcance_max, vida_min, vida_max))
    return 0 if todo_ok else 1


if __name__ == "__main__":
    sys.exit(main())
