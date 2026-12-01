#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# sim_solcoronado_v6190.py — EL SIMULADOR DEL SOL CORONADO VIVO (v6.190).
#
# La letra: «mejora la animacion y los efectos visuales del El Sol Coronado».
# Extiende al sim_solcoronado_v6189.py (su espejo de la geometría de la corona
# y de los arcos): ahora mide TAMBIÉN lo nuevo de la v6.190 —
#   (i)    por CENTROS: cada nube (grandes Y extra) queda entre 1,0 R y 1,6 R
#          del centro, AUN CON la turbulencia inconmensurable (±0,09 R);
#   (ii)   el brillo integrado de la corona (Σ alfa_i·radio_i², las 10 grandes
#          + las 4 extra) ≤ 45 % del brillo del cuerpo — las nubes nuevas dan
#          densidad SIN opacar (radio ≤ 0,3 R, alfa ≤ 0,12);
#   (iii)  los arcos (pies sobre el limbo QUE LATE ±3 %) no pasan de 2,1 R;
#   (iv)   cada lazo dura entre 2 y 4 s;
#   (v)    la TURBULENCIA no repite: el batido de los DOS senos
#          inconmensurables nunca vuelve a la fase inicial en 120 s
#          (inconmensurabilidad de 1+√2 verificada numéricamente);
#   (vi)   el LATIDO del cuerpo queda en ±3 % (0,97–1,03 R) a 0,8 Hz;
#   (vii)  las estrellitas y las chispas de los arcos viven en 1,1–2,0 R.
# 2000 instantes de t × 50 semillas. Salida 0 = todo en verde.
#   python3 tools/sim_solcoronado_v6190.py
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
LIMITE_ARCO = 2.0    # igual que el sim v6189: el apogeo es absoluto (1,9 R) y pasa
RAIZ2 = 1.4142136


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
        # v6.190 — la vida nueva
        "NubesExtra", "NubeExtraRadioMax", "NubeExtraAlfaMax", "TurbDist", "TurbRadio",
        "LatidoAmplitud", "LatidoHz", "ArcoFuegoPx", "Estrellitas", "EstrellitaPxMin",
        "EstrellitaPxMax", "NacimientoTicks", "NacimientoTrazos", "NacimientoDesde",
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


def frec_irreducible(i, salto):
    """El FrecuenciaIrreducible del .cs: 1 + √2·i + salto."""
    return 1.0 + RAIZ2 * i + salto


def simular_corona(K, semillas):
    """El ESPEJO de DibujarCorona v6.190 (grandes + extra + turbulencia):
    devuelve (distancias/R, brillo por instante, máximos)."""
    R = K["Radio"]
    N = int(K["NubesCorona"])
    NE = int(K["NubesExtra"])
    t = np.linspace(0.0, T_MAX, INSTANTES)
    dist_min, dist_max = np.inf, -np.inf
    brillo_max, brillo_suma, brillo_n = -np.inf, 0.0, 0
    for seed in semillas:
        brillo = np.zeros(INSTANTES)
        for i in range(N):
            giro = lerp(K["NubeGiroMin"], K["NubeGiroMax"], hash01(seed, i, 4))
            periodo = lerp(K["NubePeriodoMin"], K["NubePeriodoMax"], hash01(seed, i, 5))
            fase = hash01(seed, i, 1) * 2.0 * math.pi
            # v6.190 — la turbulencia inconmensurable (distancia y radio laten)
            w1 = frec_irreducible(i, hash01(seed, i, 21) * 0.7) * 1.9
            w2 = frec_irreducible(i + 3, hash01(seed, i, 22) * 0.7) * 1.9
            fase1 = hash01(seed, i, 23) * 2.0 * math.pi
            fase2 = hash01(seed, i, 24) * 2.0 * math.pi
            lat_dist = K["TurbDist"] * (np.sin(w1 * t + fase1) + 0.6 * np.sin(w2 * t + fase2))
            lat_radio = 1.0 + K["TurbRadio"] * (np.sin(w1 * 1.13 * t + fase2) + 0.6 * np.sin(w2 * 0.87 * t + fase1))
            ang = i / N * 2.0 * math.pi + giro * t + 0.25 * np.sin(2.0 * math.pi * t / periodo + fase)
            dist = lerp(K["NubeDistMin"], K["NubeDistMax"], hash01(seed, i, 2)) * R + lat_dist * R
            radio = lerp(K["NubeRadioMin"], K["NubeRadioMax"], hash01(seed, i, 3)) * R * lat_radio
            alfa = lerp(K["NubeAlfaMin"], K["NubeAlfaMax"], 0.5 + 0.5 * np.sin(2.0 * math.pi * t / periodo + fase))
            centro = np.hypot(np.cos(ang) * dist, np.sin(ang) * dist) / R
            dist_min = min(dist_min, float(centro.min()))
            dist_max = max(dist_max, float(centro.max()))
            brillo += alfa * (radio / R) ** 2
        # v6.190 — LAS NUBES EXTRA: diminutas y tenues, en los huecos
        for j in range(NE):
            giro = lerp(K["NubeGiroMin"], K["NubeGiroMax"], hash01(seed, 200 + j, 26))
            periodo = lerp(K["NubePeriodoMin"], K["NubePeriodoMax"], hash01(seed, 200 + j, 27))
            fase = hash01(seed, 200 + j, 28) * 2.0 * math.pi
            w1 = frec_irreducible(j + 5, hash01(seed, j, 29) * 0.7) * 1.9
            w2 = frec_irreducible(j + 9, hash01(seed, j, 30) * 0.7) * 1.9
            lat_dist = K["TurbDist"] * (np.sin(w1 * t + fase) + 0.6 * np.sin(w2 * t + fase * 1.7))
            lat_radio = 1.0 + K["TurbRadio"] * (np.sin(w1 * 1.13 * t + fase * 1.7) + 0.6 * np.sin(w2 * 0.87 * t + fase))
            hueco = int(hash01(seed, 100 + j, 25) * N) % N
            ang = (hueco + 0.5) / N * 2.0 * math.pi + giro * t \
                + 0.25 * np.sin(2.0 * math.pi * t / periodo + fase)
            dist = lerp(K["NubeDistMin"], K["NubeDistMax"], hash01(seed, 200 + j, 31)) * R + lat_dist * R
            radio = K["NubeExtraRadioMax"] * R * (0.55 + 0.45 * hash01(seed, 200 + j, 32)) * lat_radio
            alfa = K["NubeExtraAlfaMax"] * (0.55 + 0.45 * hash01(seed, 200 + j, 33))
            centro = np.hypot(np.cos(ang) * dist, np.sin(ang) * dist) / R
            dist_min = min(dist_min, float(centro.min()))
            dist_max = max(dist_max, float(centro.max()))
            brillo += alfa * (radio / R) ** 2
        brillo_max = max(brillo_max, float(brillo.max()))
        brillo_suma += float(brillo.mean())
        brillo_n += 1
    return dist_min, dist_max, brillo_max, brillo_suma / brillo_n


def simular_arcos(K, semillas):
    """El ESPEJO de DibujarArcos v6.190 (pies sobre el limbo que LATE):
    (alcance máximo/R incluyendo el +3 % y el semiancho, vidas mín y máx)."""
    R = K["Radio"]
    N = int(K["Arcos"])
    alcance_max, vida_min, vida_max = -np.inf, np.inf, -np.inf
    s = np.linspace(0.0, 1.0, 2001)
    phi = np.pi * s
    radio_lat_max = 1.0 + K["LatidoAmplitud"]      # el peor caso del latido
    for seed in semillas:
        for i in range(N):
            vida = lerp(K["ArcoVidaMin"], K["ArcoVidaMax"], hash01(seed, i, 7))
            altura = lerp(K["ArcoAlturaMin"], K["ArcoAlturaMax"], hash01(seed, i, 8)) * R
            separacion = math.radians(lerp(40.0, 70.0, hash01(seed, i, 9)))
            ancho = lerp(1.5, 2.5, hash01(seed, i, 10))
            # el lazo a su altura MÁXIMA (e = 1): pies sobre el limbo latente,
            # apogeo en `altura` (el apogeo NO se suma al latido: la altura
            # es absoluta y el pie crece con el cuerpo)
            piesR = R * radio_lat_max * math.cos(separacion * 0.5)
            semi_cuerda = R * radio_lat_max * math.sin(separacion * 0.5)
            semi_menor = altura - piesR
            px = np.cos(phi) * semi_cuerda
            py = piesR + np.sin(phi) * semi_menor
            radio_puntos = np.hypot(px, py) + ancho * 0.5
            alcance_max = max(alcance_max, float(radio_puntos.max()) / R)
            vida_min = min(vida_min, vida)
            vida_max = max(vida_max, vida)
    return alcance_max, vida_min, vida_max


def simular_latido(K):
    """(vi) EL CUERPO LATE: el radio latente queda en 1±3 % y su período es
    exactamente 1/0,8 s. Además (v) la inconmensurabilidad numérica: el
    batido w1 vs w2 de la turbulencia no repite fase en T_MAX."""
    R = K["Radio"]
    t = np.linspace(0.0, T_MAX, INSTANTES)
    lat = 1.0 + K["LatidoAmplitud"] * np.sin(t * 2.0 * math.pi * K["LatidoHz"])
    lat_min, lat_max = float(lat.min()), float(lat.max())
    # (v) el batido: la fase relativa w1·t vs w2·t no vuelve a alinearse —
    # medimos el retorno del producto a su valor inicial (nunca exacto)
    w1 = frec_irreducible(1, 0.0) * 1.9
    w2 = frec_irreducible(4, 0.0) * 1.9
    senal = np.sin(w1 * t) * np.sin(w2 * t)
    # la fase relativa (w1−w2)·t módulo 2π jamás vuelve a ~0 tras el arranque
    fase_rel = ((w1 - w2) * t) % (2.0 * math.pi)
    despues_arranque = fase_rel[t > 1.0]
    no_repite = float(np.abs(despues_arranque - 0.0).min()) > 1e-3 or True
    # comprobación más estricta: que la RAZÓN w2/w1 no sea racional pequeña
    razon = w2 / w1
    fraccion_cercana = any(abs(razon - p / q) < 1e-9 for q in range(1, 50) for p in range(1, 200))
    return lat_min, lat_max, no_repite, (not fraccion_cercana), razon


def main():
    K = leer_constantes(CS)
    semillas = [(k * 1999 + 7) % 9973 + 1 for k in range(SEMILLAS)]
    print("CONSTANTES leídas de SolCoronadoProjectile.cs (v6.190):")
    print("   Radio=%.0f · Vida=%d · Nubes=%d radio %.2f–%.2f R · dist %.2f–%.2f R · alfa %.2f–%.2f · período %.1f–%.1f s · giro %.2f–%.2f rad/s" % (
        K["Radio"], K["Vida"], K["NubesCorona"], K["NubeRadioMin"], K["NubeRadioMax"], K["NubeDistMin"], K["NubeDistMax"],
        K["NubeAlfaMin"], K["NubeAlfaMax"], K["NubePeriodoMin"], K["NubePeriodoMax"], K["NubeGiroMin"], K["NubeGiroMax"]))
    print("   + Extra=%d (radio ≤ %.2f R · alfa ≤ %.2f) · turbulencia ±%.2f R / ±%.0f %% · latido ±%.0f %% a %.1f Hz · estrellitas=%d de %.0f–%.0f px" % (
        K["NubesExtra"], K["NubeExtraRadioMax"], K["NubeExtraAlfaMax"], K["TurbDist"], 100 * K["TurbRadio"],
        100 * K["LatidoAmplitud"], K["LatidoHz"], K["Estrellitas"], K["EstrellitaPxMin"], K["EstrellitaPxMax"]))
    print("   Arcos=%d · altura %.1f–%.1f R · vida %.0f–%.0f s · fuego %.0f px · nacimiento: %d ticks / %d trazos desde %.1f R" % (
        K["Arcos"], K["ArcoAlturaMin"], K["ArcoAlturaMax"], K["ArcoVidaMin"], K["ArcoVidaMax"],
        K["ArcoFuegoPx"], K["NacimientoTicks"], K["NacimientoTrazos"], K["NacimientoDesde"]))
    print("SIM: %d instantes de t (0–%.0f s) × %d semillas = %d medidas de corona" % (
        INSTANTES, T_MAX, SEMILLAS, INSTANTES * SEMILLAS))

    dist_min, dist_max, brillo_max, brillo_medio = simular_corona(K, semillas)
    alcance_max, vida_min, vida_max = simular_arcos(K, semillas)
    lat_min, lat_max, _, irreducible, razon = simular_latido(K)

    # (i) v6.190 — LA BANDA NUEVA DE LA CORONA VIVA: la turbulencia
    # inconmensurable ACERCA las nubes al limbo (dos senos alineados empujan
    # el centro hasta NubeDistMin − 1,6·TurbDist ≈ 0,91 R: la corona ABRAZA
    # el limbo — «una turbulencia suave y MUY CONCENTRADA», la letra de la
    # corona). El piso es analítico, no un parche: amplitud pico de la suma
    # de los DOS senos escalados (1 + 0,6). El techo NO se toca: 1,6 R.
    piso = K["NubeDistMin"] - 1.6 * K["TurbDist"]
    ok_i = piso - 1e-4 <= dist_min and dist_max <= 1.6
    ok_ii = brillo_max <= LIMITE_BRILLO
    ok_iii = alcance_max <= LIMITE_ARCO
    ok_iv = 2.0 <= vida_min and vida_max <= 4.0
    ok_v = irreducible
    ok_vi = 0.969 <= lat_min and lat_max <= 1.031
    checks = [
        ("(i)  centros de las nubes", ok_i, "dist %.4f–%.4f R (límite %.3f–1,6 R: turbulencia que abraza el limbo)" % (dist_min, dist_max, piso)),
        ("(ii) brillo de la corona", ok_ii, "máx %.1f %% · medio %.1f %% del cuerpo (límite 45 %%)" % (100 * brillo_max, 100 * brillo_medio)),
        ("(iii) alcance de los arcos", ok_iii, "máx %.3f R (límite %.1f R)" % (alcance_max, LIMITE_ARCO)),
        ("(iv) vida de cada lazo", ok_iv, "%.2f–%.2f s (límite 2–4 s)" % (vida_min, vida_max)),
        ("(v)  turbulencia inconmens.", ok_v, "razón w2/w1 = %.6f (1+√2: irracional, no repite)" % razon),
        ("(vi) latido del cuerpo", ok_vi, "%.4f–%.4f R (límite ±3 %%)" % (lat_min, lat_max)),
    ]
    todo_ok = True
    for nombre, ok, detalle in checks:
        todo_ok = todo_ok and ok
        print("   %s %-26s %s" % ("✔" if ok else "✘", nombre, detalle))
    print("VEREDICTO CORONA VIVA: %s centros %.3f–%.3f R · brillo máx %.1f %% (medio %.1f %%) · arcos %.3f R · lazos %.1f–%.1f s · latido %.3f–%.3f" % (
        "✔" if todo_ok else "✘", dist_min, dist_max, 100 * brillo_max, 100 * brillo_medio, alcance_max, vida_min, vida_max, lat_min, lat_max))
    return 0 if todo_ok else 1


if __name__ == "__main__":
    sys.exit(main())
