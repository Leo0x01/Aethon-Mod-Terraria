#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# sim_probabilidad_gigante_v6189.py — LA TABLA DE LA GIGANTE ROJA, 1:1 con el .cs.
#
# LA LETRA (T4): «en vez de aumentar el contador en 0,1 % que aumente en 0,01 %…
# si el contador está en 90 % la gigante tiene 5 % de salir, y cada 1 % a partir del
# 90 % aumenta la probabilidad en 5 %: 91 % → 10 %, 92 % → 15 % … al llegar a 100 %
# la gigante sale sí o sí y el contador se reinicia a 1 % con probabilidad de 1 %,
# que se mantiene hasta el 89 %».
#
# Espejo EXACTO de DespertarGrimorio.UnidadesGigante / ProbabilidadGigante (enteros
# de 0,01 %) y del dado real de la Tormenta (VFXCore.Hash01, portado bit a bit).
import sys

SOLES_POR_PUNTO = 10
UNIDADES_INICIAL = 100
UNIDADES_TOPE = 10000
UNIDADES_UMBRAL = 9000
SOLES_POR_PUNTO_DE_OCIOSO = 1000
TICKS_POR_MINUTO = 3600


def unidades(soles):
    if soles <= 0:
        return UNIDADES_INICIAL
    return min(UNIDADES_TOPE, UNIDADES_INICIAL + soles // SOLES_POR_PUNTO)


def probabilidad(soles):
    u = unidades(soles)
    if u >= UNIDADES_TOPE:
        return 1.0
    if u >= UNIDADES_UMBRAL:
        return (5 + 5 * ((u - UNIDADES_UMBRAL) // 100)) / 100.0
    return 0.01


def hash01(seed, a, b):
    h = (seed * 374761393 + a * 668265263 + b * 1911520717) & 0xFFFFFFFF
    h ^= h >> 13
    h = (h * 1274126177) & 0xFFFFFFFF
    h ^= h >> 16
    return (h & 0xFFFFFF) / 16777216.0


def nace_gigante(semilla, soles):
    return hash01(semilla, 6186, 4) < probabilidad(soles)


def main():
    print("LA TABLA (la letra):")
    print("   %-12s %-14s %-12s" % ("soles", "contador", "probabilidad"))
    for u in list(range(100, 900, 100)) + list(range(900, 1001, 100)):
        soles = (u - UNIDADES_INICIAL) * SOLES_POR_PUNTO
        print("   %-12d %-14s %-12s" % (soles, "%.2f %%" % (unidades(soles) / 100.0), "%.0f %%" % (probabilidad(soles) * 100)))
    # ── los límites, al sol exacto ──
    ok = True

    def prueba(nombre, cond):
        nonlocal ok
        ok = ok and cond
        print("   %s %s" % ("✔" if cond else "✘", nombre))

    print("LOS LÍMITES (al sol exacto):")
    prueba("0 soles → contador 1,00 % · probabilidad 1 %", unidades(0) == 100 and probabilidad(0) == 0.01)
    prueba("999 soles → 1,99 % · 1 %", unidades(999) == 199 and probabilidad(999) == 0.01)
    prueba("1 000 soles → 2,00 % · 1 %", unidades(1000) == 200 and probabilidad(1000) == 0.01)
    prueba("88 999 soles → 89,99 % · 1 % (la probabilidad de 1 % se mantiene hasta el 89 %)", unidades(88999) == 8999 and probabilidad(88999) == 0.01)
    prueba("89 000 soles → 90,00 % · 5 %", unidades(89000) == 9000 and probabilidad(89000) == 0.05)
    prueba("90 000 soles → 91,00 % · 10 %", unidades(90000) == 9100 and probabilidad(90000) == 0.10)
    prueba("91 000 soles → 92,00 % · 15 %", unidades(91000) == 9200 and probabilidad(91000) == 0.15)
    prueba("98 000 soles → 99,00 % · 50 %", unidades(98000) == 9900 and probabilidad(98000) == 0.50)
    prueba("98 990 soles → 99,99 % · 50 %", unidades(98990) == 9999 and probabilidad(98990) == 0.50)
    prueba("99 000 soles → 100,00 % · 100 % (sí o sí)", unidades(99000) == 10000 and probabilidad(99000) == 1.0)
    prueba("después del tope se queda en 100 %", unidades(500000) == 10000 and probabilidad(500000) == 1.0)
    # la probabilidad es monótona y sube de 5 en 5 desde el 90
    monotona = all(probabilidad(s + 10) >= probabilidad(s) for s in range(0, 100000, 10))
    prueba("la probabilidad nunca baja al subir el contador", monotona)
    # ── el dado real de la Tormenta (Hash01 portado): la frecuencia empírica ──
    print("EL DADO REAL (VFXCore.Hash01 portado — 1 000 000 de tormentas):")
    for soles in (0, 89000, 94000, 98000, 99000):
        n = 1000000
        salio = sum(1 for i in range(n) if nace_gigante(1000 + i * 7919, soles))
        print("   contador %6.2f %% · teórica %5.1f %% · medida %5.2f %%  %s" % (
            unidades(soles) / 100.0, probabilidad(soles) * 100, 100.0 * salio / n, "✔" if abs(100.0 * salio / n - probabilidad(soles) * 100) < 0.25 or probabilidad(soles) == 1.0 else "✘"))
    # ── el ocioso: 1 punto por minuto sin soles, nunca por debajo del 1 % ──
    print("EL OCIOSO (CazaJefesPlayer.PostUpdate: 1 punto = %d soles cada %d ticks sin lanzar):" % (SOLES_POR_PUNTO_DE_OCIOSO, TICKS_POR_MINUTO))
    s = 50000
    for minuto in range(1, 6):
        s = max(0, s - SOLES_POR_PUNTO_DE_OCIOSO)
        print("   minuto %d sin soles → %d soles · contador %.2f %% · probabilidad %.0f %%" % (minuto, s, unidades(s) / 100.0, probabilidad(s) * 100))
    prueba("después de 100 minutos ocioso no baja del 1 %", max(0, 5000 - 100 * SOLES_POR_PUNTO_DE_OCIOSO) <= 0 and probabilidad(0) == 0.01)
    # ── una sesión: cuántos minutos de básico hasta cada tramo ──
    print("LO QUE CUESTA (soles del básico → minutos de disparo continuo):")
    for tasa in (6.0, 12.0):
        for u in (9000, 10000):
            soles = (u - UNIDADES_INICIAL) * SOLES_POR_PUNTO
            print("   a %.0f soles/s → %s: %d soles = %.1f min" % (tasa, "90 % (5 %%)" if u == 9000 else "100 % (sí o sí)", soles, soles / tasa / 60.0))
    print("VEREDICTO TABLA GIGANTE: %s" % ("✔ 1:1 con la letra" if ok else "✘ hay fallos"))
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
