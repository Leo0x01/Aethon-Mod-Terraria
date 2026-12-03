#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
sim_barra_devoramundo_v6195.py — EL SIM FIEL DEL REBOSE DEL RELLENO ROJO (v6.195 · T4).

La letra: «la barra del Devoramundo se sigue desborda» + «lo que se desborda es el
relleno rojo de la barra de vida». El Devoramundo del mod es el DEVORADOR DE MUNDOS
(FaucesGlobalNPC.EsSegmentoDelDevoramundo: tipos 13/14/15).

QUÉ SIMULA (cada paso es una línea del código REAL decompilado de tModLoader 1.4.4):
  · BigProgressBarSystem.TryFindingNPCToTrack → TryTracking: la barra se elige POR NPC:
    si BossBar != null usa esa; si no, la del diccionario (13/14/15 →
    EaterOfWorldsProgressBar).
  · NPC.AI_006_Worms: si muere la pieza de delante (o de detrás), la vecina se muta
    («type = 13/15; SetDefaultsKeepPlayerInteraction(type)»): SetDefaults pone
    BossBar = null y crea globals frescos; la fracción de vida se conserva.
  · EaterOfWorldsProgressBar.ValidateAndCollectNecessaryInfo:
    vida = Σ vida de TODAS las piezas 13..15 activas;
    máximo = _segmentForReference.lifeMax (un SetDefaults(14) cada frame) × 67.
  · BossBarLoader.DrawFancyBar_TML: relleno = (int)(456 · vida / máximo), ajustado a par.

El sello del mod (JefeInteriorGlobalNPC): stats ×(1 + 0,25·(nivel−1)) × 1,5.
El hook de SetDefaults re-adopta la pieza mutada:
  · ANTES (≤ v6.194): solo si queda una CABEZA sellada viva.
  · AHORA (v6.195): si la pieza YA era nuestra (registro por ranura) o queda cabeza.

QUÉ VERIFICA: que el relleno dibujado NUNCA pase de 456 px (el marco). El modo
«antes» debe REPRODUCIR el rebose (la cura no es un placebo).

Veredicto: «VEREDICTO BARRA v6.195: ✔» o el grito del fallo.
"""
import random
import sys

BASE = 150            # vida base de cabeza/cuerpo/cola (NPC.SetDefaults, tML 1.4.4)
CUERPOS = 65          # NPC.GetEaterOfWorldsSegmentsCount() en clásico
PIEZAS = CUERPOS + 2  # cabeza + 65 cuerpos + cola
MARCO = 456           # BossBarLoader.DrawFancyBar_TML


def relleno(vida, maximo):
    """(int)(456 · vida / máximo), menos el resto par — tal cual lo dibuja tML."""
    if maximo <= 0:
        return -(2 ** 31)          # (int)(x/0) no está definido: el caso que hay que evitar
    n = int(MARCO * vida / maximo)
    return n - n % 2


class Pieza:
    __slots__ = ("tipo", "vida", "max", "sellada", "nivel", "activa")

    def __init__(self, tipo, nivel):
        self.tipo = tipo            # 13 cabeza · 14 cuerpo · 15 cola
        self.nivel = nivel
        mult = 1 + 0.25 * (nivel - 1)
        self.max = int(BASE * mult * 1.5)   # AplicarStats del sello
        self.vida = self.max
        self.sellada = True
        self.activa = True


def correr(modo, semilla, matar_cabeza_primero):
    """Devuelve (peor_relleno, ticks_con_rebose, piezas_sin_sello_vistas)."""
    random.seed(semilla)
    worm = [Pieza(13 if i == 0 else (15 if i == PIEZAS - 1 else 14), NIVEL) for i in range(PIEZAS)]
    registro = {}                   # ranura → nivel (la memoria del sello v6.195)
    for i, p in enumerate(worm):
        registro[i] = NIVEL
    peor = 0
    reboses = 0
    sin_sello_vistas = 0
    if matar_cabeza_primero:
        worm[0].vida = 0

    for tick in range(TICKS):
        # 1) EL DAÑO: el portador golpea piezas al azar.
        for _ in range(GOLPES_POR_TICK):
            vivas = [p for p in worm if p.activa]
            if not vivas:
                break
            p = random.choice(vivas)
            p.vida -= DANO_POR_GOLPE
        # 2) LA MUERTE y la MUTACIÓN de vanilla (misma fracción, sello borrado).
        for i, p in enumerate(worm):
            if not p.activa or p.vida > 0:
                continue
            p.activa = False
            if i > 0 and worm[i - 1].activa and worm[i - 1].vida > 0:
                mutar(worm[i - 1], 13, worm, registro, modo)       # la de detrás → cabeza
            if i + 1 < PIEZAS and worm[i + 1].activa and worm[i + 1].vida > 0:
                mutar(worm[i + 1], 15, worm, registro, modo)       # la de delante → cola
        if not any(p.activa for p in worm):
            break
        # 3) LA BARRA: tML apunta a la pieza más cercana al jugador; el gusano se
        #    mueve, así que la más cercana va cambiando (recorremos la lista).
        vivas = [p for p in worm if p.activa]
        mas_cercana = vivas[tick % len(vivas)]
        hay_cabeza_sellada = any(p.activa and p.sellada and p.tipo == 13 for p in worm)
        suma_vida = sum(max(0, p.vida) for p in worm if p.activa)
        if mas_cercana.sellada:
            # NUESTRA barra: suma del cuerpo + clampeo final de ModifyInfo.
            suma_max = sum(p.max for p in worm if p.activa and p.sellada)
            vida, maximo = suma_vida, max(1.0, suma_max)
        else:
            # LA BARRA DE VANILLA: máximo = SetDefaults(14) de referencia × 67.
            # Ese NPC de referencia pasa por NUESTRO hook: solo se viste del sello
            # si queda una cabeza sellada (no está en Main.npc: el registro no aplica).
            ref = BASE * (1 + 0.25 * (NIVEL - 1)) * 1.5 if hay_cabeza_sellada else BASE
            vida, maximo = suma_vida, ref * PIEZAS
            sin_sello_vistas += 1
            if CON_RED_DE_SEGURIDAD and any(p.activa and p.sellada for p in worm):
                vida = min(vida, maximo)       # BarraInteriorGlobal.PreDraw (v6.195)
        r = relleno(vida, maximo)
        if r > MARCO:
            reboses += 1
        peor = max(peor, r)
    return peor, reboses, sin_sello_vistas


def mutar(p, nuevo_tipo, worm, registro, modo):
    """«type = nuevo; SetDefaultsKeepPlayerInteraction(type)» + nuestro hook."""
    fraccion = p.vida / p.max if p.max > 0 else 0.0
    p.tipo = nuevo_tipo
    p.sellada = False                                    # BossBar = null, globals frescos
    p.max = BASE                                         # defaults de vanilla
    p.vida = int(p.max * fraccion)                       # la IA conserva la fracción
    if modo == "antes":
        if any(q.activa and q.sellada and q.tipo == 13 for q in worm):
            adoptar(p)
    else:
        ranura = worm.index(p)
        if registro.get(ranura, 0) > 0 or any(q.activa and q.sellada and q.tipo == 13 for q in worm):
            adoptar(p)
            registro[ranura] = NIVEL


def adoptar(p):
    """El bloque de adopción del hook de SetDefaults."""
    p.sellada = True
    p.max = int(BASE * (1 + 0.25 * (NIVEL - 1)) * 1.5)
    p.vida = p.max        # SetDefaults termina con «life = lifeMax»


NIVEL = int(sys.argv[1]) if len(sys.argv) > 1 else 8
TICKS = 60_000
GOLPES_POR_TICK = 3
DANO_POR_GOLPE = 900
CON_RED_DE_SEGURIDAD = True

fallos = []
for modo, red in (("antes", False), ("registro", False), ("registro+red", True)):
    for cabeza_primero in (False, True):
        CON_RED_DE_SEGURIDAD = red
        peor, reboses, vistas = correr("antes" if modo == "antes" else "ahora", 6195 + cabeza_primero, cabeza_primero)
        print(f"nivel {NIVEL:>2} · {modo:<13} · cabeza primero={cabeza_primero!s:<5} · "
              f"peor relleno={peor:>6} px · ticks con rebose={reboses:>6} · "
              f"veces con la barra de vanilla={vistas:>6}")
        if modo == "antes" and cabeza_primero and reboses == 0:
            # Sin cabeza sellada (la original murió) es cuando el código antiguo
            # pierde el sello: ahí DEBE reproducirse el rebose.
            fallos.append("el modo ANTES no reprodujo el rebose con la cabeza original muerta")
        if modo != "antes" and reboses != 0:
            fallos.append(f"{modo} todavía rebosa (cabeza primero={cabeza_primero})")

if fallos:
    print("VEREDICTO BARRA v6.195: ✘")
    for f in fallos:
        print("  - " + f)
    sys.exit(1)
print("VEREDICTO BARRA v6.195: ✔")
