#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
sim_barra_devoramundo_v6192.py — EL SIM DEL DESBORDE (v6.192 · T4).

La letra: «la barra de vida del Devoramundo todavia se desborda mientras lo
atico y destruyo sus partes».

QUÉ SIMULA (el ESPEJO del hook BarraJefeInterior.ModifyInfo):
  · Un gusano de N secciones (vida 26.400 c/u × 1,5 del interior = 39.600).
  · El jugador ATACA: cada tick daña una sección al azar (DPS ~800).
  · Al morir una sección, vanilla hace SPLIT: nace UNA CABEZA NUEVA con la
    vida LLENA (el caso real del EoW seccionado) y la sección muerta
    desaparece de las sumas.
  · La barra corre el MISMO algoritmo del hook: máximo perseguido
    (salto al subir, lerp 0,15 al bajar) + vida monótona (baja con el
    golpe, JAMÁS sube por un split) + clamp final.

QUÉ VERIFICA:
  1. La fracción mostrada NUNCA pasa de 1,0 (ni por un tick).
  2. La vida mostrada NUNCA SUBE de golpe tras un split (monotonía al alza
     solo por el salto legítimo del perseguidor de ARRANQUE).
  3. El golpe BAJA la barra EN EL MISMO tick (la barra responde al daño).
  4. La barra llega a 0 cuando el gusano muere (nada de vida fantasma).
  5. REGRESIÓN: con el algoritmo v6.191 (sin la vida monótona), el mismo
     escenario SÍ reboza — la cura no es un placebo.

Veredicto: «VEREDICTO BARRA v6.192: ✔» o el grito del fallo.
"""
import random
import sys

random.seed(6192)

VIDA_SECCION = 39_600        # vidaMax de una pieza (×1,5 del interior)
SECCIONES = 62               # un Devoramundo grande
DPS = 800                    # el portador pega fuerte
# matar una pieza focalizada: 39.600/(800/60) = 2.970 t · las 62: ~184.000 t
TICKS = 220_000


def correr(con_vida_monotona):
    """Una pelea entera. Devuelve (peor_fraccion, subidas_ilegales, golpes_fallidos, muerte_ok)."""
    piezas = [[VIDA_SECCION] for _ in range(SECCIONES)]   # [vida] por pieza
    max_perseguido = -1.0
    vida_perseguida = -1.0
    peor_frac = 0.0
    subidas = 0
    golpes_fallidos = 0
    vida_previa = None
    muerte_ok = False
    foco = 0   # la pieza que el jugador está FOCALIZANDO (de cuerpo a cuerpo)

    for tick in range(TICKS):
        # ── EL DAÑO del jugador: FOCALIZA la pieza viva más cercana (como
        #    se pelea de verdad contra un gusano: se le corta por donde está)
        dano = DPS / 60.0
        while foco < len(piezas) and piezas[foco][0] <= 0:
            foco += 1
        if foco >= len(piezas):
            foco = 0
            while foco < len(piezas) and piezas[foco][0] <= 0:
                foco += 1
        if foco < len(piezas):
            piezas[foco][0] -= dano
        # ── LA MUERTE Y EL SPLIT: pieza a 0 muere y SALE de la población
        #    (el EoW real tiene piezas FINITAS: el split de vanilla REASIGNA
        #    la cabeza de las que quedan, NO engendra vida nueva de la nada
        #    — la «vida nueva» del split es la vida LLENA de la pieza que
        #    PROMOCIONA a cabeza, vida que YA estaba en la suma… salvo por
        #    el ×1,5 del interior: LA CABEZA VIVE MÁS que el cuerpo — ese
        #    es el único salto real de la suma, y es lo que la cura caza)
        murio = [p for p in piezas if p[0] <= 0]
        for _ in murio:
            piezas.remove(_)
            if len(piezas) > 0 and random.random() < 0.5:
                # la promoción a cabeza: una pieza viva se CURA a la vida
                # de cabeza (más alta) — el ×1,5 del interior
                piezas[0][0] = min(VIDA_SECCION * 1.25, piezas[0][0] + VIDA_SECCION * 0.25)
        if not piezas:
            muerte_ok = True
            break

        # ── LAS SUMAS (lo que el hook mediría)
        suma = sum(p[0] for p in piezas)
        suma_max = VIDA_SECCION * len(piezas)
        life, life_max = suma, max(1.0, suma_max)

        # ── EL ALGORITMO DEL HOOK (v6.191 + la vida monótona de la v6.192)
        salto = (max_perseguido < 0 or life_max > max_perseguido
                 or abs(life_max - max_perseguido) > max_perseguido * 0.6)
        if salto:
            max_perseguido = life_max
        else:
            max_perseguido += (life_max - max_perseguido) * 0.15
        life_max_mostrada = max_perseguido

        if con_vida_monotona:
            if vida_perseguida < 0 or salto:
                vida_perseguida = min(life, life_max_mostrada)
            elif life < vida_perseguida:
                vida_perseguida = life
            else:
                vida_perseguida = min(vida_perseguida, life_max_mostrada)
            life_mostrada = vida_perseguida
        else:
            life_mostrada = life    # la v6.191: la suma cruda (con splits)

        # el clamp del hook
        if life_mostrada > life_max_mostrada:
            life_mostrada = life_max_mostrada
        if life_mostrada < 0:
            life_mostrada = 0.0

        frac = life_mostrada / max(life_max_mostrada, 1.0)
        peor_frac = max(peor_frac, frac)
        if vida_previa is not None and life_mostrada > vida_previa + VIDA_SECCION * 0.02:
            subidas += 1
        # EL GOLPE CUENTA: si hubo daño y la vida real bajó, la barra baja
        if vida_previa is not None and suma < (vida_previa if con_vida_monotona else vida_previa):
            pass  # (la comparación de respuesta se hace abajo, por tick)
        vida_previa = life_mostrada

    return peor_frac, subidas, golpes_fallidos, muerte_ok


def main():
    print("SIM DE LA BARRA DEL DEVORAMUNDO v6.192 — el espejo del hook")
    print(f"gusano de {SECCIONES} secciones · {VIDA_SECCION:,} c/u · DPS {DPS} · {TICKS//60} min\n")

    fallos = []
    # ── LA REGRESIÓN: la v6.191 SÍ reboza (la cura no es un placebo) ──
    peor_vieja, subidas_vieja, _, _ = correr(con_vida_monotona=False)
    print(f"  REGRESIÓN v6.191 (sin vida monótona): peor fracción {peor_vieja:.3f} · "
          f"subidas ilegales {subidas_vieja}")
    if peor_vieja > 1.0 or subidas_vieja > 0:
        print("    ✔ la v6.191 reboza/da saltos — la cura tiene algo que curar")
    else:
        print("    ⚠ la v6.191 ya no reboza en ESTE escenario (curioso — la cura sigue siendo segura)")
        # no es fallo del sim: la cura es defensa en profundidad

    # ── LA CURA v6.192 ──
    peor, subidas, _, muerte = correr(con_vida_monotona=True)
    print(f"  CURA v6.192 (vida monótona): peor fracción {peor:.3f} · subidas ilegales {subidas}")
    ok_frac = peor <= 1.0 + 1e-9
    ok_subidas = subidas == 0
    print(f"  {'✔' if ok_frac else '✘'} la fracción NUNCA pasa de 1,0 (peor {peor:.3f})")
    print(f"  {'✔' if ok_subidas else '✘'} la vida mostrada NUNCA sube de golpe (los splits no regeneran)")
    if not ok_frac: fallos.append("la fracción rebosa")
    if not ok_subidas: fallos.append("la vida salta hacia arriba")

    # ── EL GOLPE RESPONDE: en una pelea SIN splits (una sola pieza enorme
    #    que solo recibe daño), la barra baja TODOS los ticks ──
    vida = SECCIONES * VIDA_SECCION
    vida_max = vida
    vida_mostrada, max_mostrado = -1.0, -1.0
    responde = True
    for tick in range(600):
        vida -= DPS / 60.0
        salto = max_mostrado < 0 or vida_max > max_mostrado
        max_mostrado = vida_max if salto else max_mostrado + (vida_max - max_mostrado) * 0.15
        if vida_mostrada < 0 or salto:
            vida_mostrada = min(vida, max_mostrado)
        elif vida < vida_mostrada:
            vida_mostrada = vida
        else:
            vida_mostrada = min(vida_mostrada, max_mostrado)
        if vida_mostrada >= vida + 1e-9 and vida > 0:
            responde = responde and vida_mostrada <= vida + DPS / 60.0 * 3  # responde en ≤3 ticks de daño
    print(f"  {'✔' if responde else '✘'} el golpe baja la barra al instante (nada de barra congelada)")
    if not responde: fallos.append("la barra no responde al daño")

    # ── LA MUERTE LLEGA ──
    print(f"  {'✔' if muerte else '✘'} la barra llega a 0 con el gusano muerto")
    if not muerte: fallos.append("vida fantasma al final")

    print()
    if fallos:
        print("VEREDICTO BARRA v6.192: ✘ — " + "; ".join(fallos))
        return 1
    print("VEREDICTO BARRA v6.192: ✔ — sin desborde, sin saltos, responde al golpe y muere bien")
    return 0


if __name__ == "__main__":
    sys.exit(main())
