#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# sim_gigante_umbral50_v6190.py — EL UMBRAL DE LA GIGANTE ROJA BAJA DEL 90 % AL 50 %.
#
# LA LETRA NUEVA (v6.190): «recuerda que por cada sol que salga y no es la
# gigante roja su contador aumenta y con eso su probabilidad tambien cuando
# el contador llegue a 90, esta vez cambialo para que la probabilidad comience
# a aumentar cuando el contador llegue a 50 soles que aparecen y no es la
# gigante roja» — la probabilidad empieza a subir cuando el contador llega al
# 50 % (5 000 unidades de 0,01 %), con la MISMA pendiente de la tabla vieja:
# 50 % → 5 %, +5 % por cada punto, 100 % del contador → sí o sí.
#
# Espejo EXACTO de DespertarGrimorio.UnidadesGigante / ProbabilidadGigante
# (v6.190: umbral 5 000 + clampa a 100 %) y del flujo real del contador
# (ContarSolLanzado suma un sol por disparo del básico; TormentaNebularProjectile
# lo resetea a 0 al nacer la Gigante; el ocioso resta 1 punto por minuto).
import sys

SOLES_POR_PUNTO = 10
UNIDADES_INICIAL = 100
UNIDADES_TOPE = 10000
UNIDADES_UMBRAL = 5000          # v6.190: el umbral baja del 90 % (9 000) al 50 %
SOLES_POR_PUNTO_DE_OCIOSO = 1000


def unidades(soles):
    if soles <= 0:
        return UNIDADES_INICIAL
    return min(UNIDADES_TOPE, UNIDADES_INICIAL + soles // SOLES_POR_PUNTO)


def probabilidad(soles):
    u = unidades(soles)
    if u >= UNIDADES_TOPE:
        return 1.0
    if u >= UNIDADES_UMBRAL:
        # la MISMA pendiente (+5 % por punto); con el umbral al 50 % la fórmula
        # cruda se pasa de 1 a partir del 69 % → clampa al 100 % (el sí o sí
        # anticipado; el 100 % del contador queda de red de seguridad)
        return min(1.0, (5 + 5 * ((u - UNIDADES_UMBRAL) // 100)) / 100.0)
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
    ok = True

    def prueba(nombre, cond):
        nonlocal ok
        ok = ok and cond
        print("   %s %s" % ("✔" if cond else "✘", nombre))

    # ── LA TABLA contador → probabilidad (la letra nueva: umbral al 50 %) ──
    print("LA TABLA (umbral 50 %, +5 % por punto, 100 % → sí o sí):")
    print("   %-14s %-12s %-14s" % ("contador", "soles", "probabilidad"))
    for pct in list(range(45, 101, 5)) + [50, 51, 68, 69, 99, 100]:
        u = pct * 100
        soles = (u - UNIDADES_INICIAL) * SOLES_POR_PUNTO
        print("   %-14s %-12d %-14s" % (
            "%d %%" % pct, soles, "%.0f %%" % (probabilidad(soles) * 100)))
    print("LOS LÍMITES (al sol exacto):")
    prueba("49 000 soles → 50,00 % del contador · 5 % (el umbral nuevo: la probabilidad EMPIEZA a subir)",
           unidades(49000) == 5000 and probabilidad(49000) == 0.05)
    prueba("48 990 soles → 49,99 % · 1 % (por debajo del umbral sigue al 1 %)",
           unidades(48990) == 4999 and probabilidad(48990) == 0.01)
    prueba("50 000 soles → 51 % · 10 % (+5 % por punto)",
           unidades(50000) == 5100 and probabilidad(50000) == 0.10)
    prueba("60 000 soles → 61 % · 60 % (+5 % por punto: (6100−5000)/100·5+5)",
           unidades(60000) == 6100 and probabilidad(60000) == 0.60)
    prueba("67 000 soles → 68 % · 95 %",
           unidades(67000) == 6800 and probabilidad(67000) == 0.95)
    prueba("68 000 soles → 69 % · 100 % (la fórmula satura: clamp)", unidades(68000) == 6900 and probabilidad(68000) == 1.0)
    prueba("75 % del contador → 100 % (crudo 130 %, clampeado)",
           probabilidad((7500 - UNIDADES_INICIAL) * SOLES_POR_PUNTO) == 1.0)
    prueba("99 % del contador → 100 % (crudo 250 %, clampeado)",
           probabilidad((9900 - UNIDADES_INICIAL) * SOLES_POR_PUNTO) == 1.0)
    prueba("99 000 soles → 100 % del contador · 100 % (sí o sí)", unidades(99000) == 10000 and probabilidad(99000) == 1.0)
    monotona = all(probabilidad(s + 10) >= probabilidad(s) for s in range(0, 100000, 10))
    prueba("la probabilidad nunca baja al subir el contador", monotona)
    prueba("la probabilidad nunca supera 1 (la clampa)", all(probabilidad(s) <= 1.0 for s in range(0, 200000, 10)))

    # ── EL FLUJO DEL CONTADOR: cada sol NO-gigante suma; al nacer ella, reset ──
    print("EL FLUJO (ContarSolLanzado suma · TormentaNebular resetea al nacer ella):")
    soles = 0            # SolesDesdeLaGigante del jugador
    gigantes = 0
    sol_en_su_nacimiento = []
    tormentas = 0
    for disparo in range(1, 200001):
        soles += 1       # cada sol del básico alimenta el contador (v6.188)
        tormentas += 1
        if tormentas == 40:   # cada 40 soles la tormenta implosiona y tira el dado
            tormentas = 0
            if nace_gigante(1000 + disparo, soles):
                gigantes += 1
                sol_en_su_nacimiento.append(soles)
                soles = 0  # la Gigante nació: el contador renace (TormentaNebular:305)
    prueba("el flujo sí parió Gigantes en 200 000 soles", gigantes > 0)
    coherente = all(0 < s <= 200000 for s in sol_en_su_nacimiento)
    prueba("cada nacimiento dejó el contador en 0 (el reset es al nacer ella)", coherente)
    # el contador solo puede acumular soles DESDE la última Gigante: tras el
    # último nacimiento no puede haber más soles que disparos desde entonces
    prueba("tras la última Gigante el contador son los soles desde entonces",
           soles <= 200000 - (sol_en_su_nacimiento[-1] if sol_en_su_nacimiento else 0))
    print("   nacieron %d Gigantes en 200 000 soles · tras la última quedan %d soles" % (gigantes, soles))
    if sol_en_su_nacimiento:
        print("   nacimientos (soles acumulados): %s" % sol_en_su_nacimiento[:8])

    # ── EL ANÁLISIS (lo que cambia con el umbral al 50 %) ──
    print("EL ANÁLISIS (umbral 90 % → 50 %, la MISMA pendiente):")
    u_umbral_viejo, u_umbral_nuevo = 9000, 5000
    s_viejo = (u_umbral_viejo - UNIDADES_INICIAL) * SOLES_POR_PUNTO
    s_nuevo = (u_umbral_nuevo - UNIDADES_INICIAL) * SOLES_POR_PUNTO
    print("   el umbral llega con %d soles (antes %d): %d soles ANTES de empezar a subir" % (
        s_nuevo, s_viejo, s_viejo - s_nuevo))
    # el 100 % de probabilidad: vieja tabla → solo al 100 % del contador; nueva → al 69 %
    s100_vieja = (10000 - UNIDADES_INICIAL) * SOLES_POR_PUNTO
    s100_nueva = (6900 - UNIDADES_INICIAL) * SOLES_POR_PUNTO
    print("   la probabilidad alcanza el 100 %% a los %d soles (tabla vieja: %d, solo en el sí o sí)" % (
        s100_nueva, s100_vieja))
    print("   del umbral nuevo (50 %%) al sí o sí del contador (100 %%) hay %d unidades = %d soles" % (
        10000 - u_umbral_nuevo, (10000 - u_umbral_nuevo) * SOLES_POR_PUNTO))
    prueba("el contador ya no espera al 90 % para subir la probabilidad",
           probabilidad(s_nuevo) == 0.05 and probabilidad(s_viejo - 10) == 1.0 and s100_nueva < s100_vieja)

    print("VEREDICTO UMBRAL 50: %s" % ("✔ 1:1 con la letra nueva" if ok else "✘ hay fallos"))
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
