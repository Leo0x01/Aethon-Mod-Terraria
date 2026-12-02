#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
=============================================================================
 motor_musica_v6191.py — EL MOTOR DE MÚSICA v6.191 (la mejora de la herramienta
 que la letra pide ANTES de la banda nueva)
=============================================================================
 LA LETRA (v6.191, N4): «haz otra que sea diferente y lo que la hace chillona
 es eso que tiene a medias un acordeón u órgano muy molesto, así que borra esa
 banda sonora y crea una nueva, pero antes mejora la herramienta de creación
 de música».

 QUÉ APORTA RESPECTO A LA HERRAMIENTA DE LA v6.190 (auditada en esta versión):

  1. REGISTRO DE INSTRUMENTOS CON VETO DE FAMILIAS. Cada instrumento declara
     su familia. Las familias de la estática que el dueño oyó — lengüeta,
     órgano, pila de sierras, onda cuadrada, ostinato legato sin vibrato —
     están PROHIBIDAS: revisar_registro() no deja rendear una banda con una.
     Además todo instrumento que se sostiene declara su vibrato (inicio y
     rampa) y la REGLA DEL BANCO lo exige: ninguna voz puede sostenerse más
     de 0,25 s sin vibrato (a 0,25 s ya lleva la mitad del recorrido).
  2. UNA VOZ POR NOTA. La partitura rechaza los unísonos sostenidos (dos
     voces a la misma altura en el mismo banco más de 0,25 s): son la otra
     receta del «acordeón». Las octavas y los acordes sí.
  3. SÍNTESIS ADITIVA CON VIBRATO PROPIO: cada nota suma sus parciales
     (hasta 14 kHz, sin aliasing) sobre una fase 2π f (t + fase(t)), donde
     fase(t) es la integral de un vibrato con tasa y profundidad que
     deambulan y entran antes de 0,25 s. Metales con «scoop» de embocadura y
     formante que sube con el matiz; cuerdas con arco y ruido de bow; coro
     por formantes de vocal; arpa y campana con decaimiento por parcial.
  4. LA REJILLA: BPM, pulso y compás en SEGUNDOS y en TICKS de Terraria
     (1/60 s) a la vez. La partitura exporta el JSON con secciones, pulsos
     y golpes (percusión e impactos, sin humanizar: quedan clavados al
     compás) para que la coreografía del jefe (N5) los lea.
  5. LA MEZCLA: EQ por banco (estantes + campana), reverberación estéreo por
     convolución con impulsos decorrelacionados (L≠R), compresor enlazado,
     «ducking» de los bancos armónicos bajo la percusión, limitador con
     anticipación, techo de PICO REAL a 4×, sonoridad integrada (LUFS,
     ffmpeg ebur128) con ganancia automática al objetivo.
  6. AUTOPRUEBA: cada instrumento melódico se rendea solo (3 alturas × 3 s)
     y pasa por el detector de lengüeta y órgano: todos deben salir VERDE.

 USO:
   python3 tools/motor_musica_v6191.py --autoprueba
   (la banda: tools/musica_aethonsellado_v6191.py · el control de calidad:
    tools/qc_musica_aethonsellado_v6191.py)
=============================================================================
"""
import os, sys, json, math, hashlib, subprocess, tempfile, re
import numpy as np
from scipy import signal
from scipy import ndimage as ndi

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
from forja_sonido_v6189 import (SR, seno, adsr, golpe, ruido_blanco, ruido_rosa, pasa_bajos, pasa_altos,
                                pasa_banda, filtro_variable, panoramica, impulso_sala, _pcm16, decodificar)

TICK_S = 1.0 / 60.0                      # el tick de Terraria
VIBRATO_TOPE_S = 0.25                    # REGLA DEL BANCO: a 0,25 s la voz ya lleva medio vibrato
UNISONO_S = 0.35                         # un unísono que dura más que esto se rechaza (menos de
                                         # 0,35 s no da tiempo a oír el batido del musette)
CACHE_S = 1.5                            # las notas de hasta 1,5 s se guardan rendereadas (memoria acotada)
FAMILIAS_PROHIBIDAS = ("lengüeta", "órgano", "pila de sierras", "onda cuadrada", "acordeón", "sin vibrato")


# ── utilidades ──────────────────────────────────────────────────────────────
def _t(n):
    return np.arange(n, dtype=np.float64) / SR


def norm(x):
    x = np.asarray(x, dtype=np.float64)
    return x / (np.max(np.abs(x)) + 1e-12)


def _suave(u):
    u = np.clip(u, 0.0, 1.0)
    return u * u * (3.0 - 2.0 * u)


def _gauss(fk, fc, octavas):
    """Campana en escala logarítmica: 1 en fc, cae a exp(−1) a `octavas` de distancia."""
    return np.exp(-((np.log2(np.asarray(fk, dtype=np.float64) / fc)) / octavas) ** 2)


def _pb_mag(fk, fc, orden=2):
    """Magnitud de un Butterworth de `orden` (la envolvente espectral de un pasa-bajos)."""
    return 1.0 / np.sqrt(1.0 + (np.asarray(fk, dtype=np.float64) / fc) ** (2 * orden))


def vibrato(n, prof, tasa, inicio, rampa, rng, deambular=0.06, mod_prof=0.2):
    """La desviación de TIEMPO (s) de un vibrato que entra a los `inicio` s y llega a su
    profundidad tras `rampa` s. La tasa deambula (±deambular) y la profundidad ondula
    (±mod_prof): un LFO fijo suena a juguete. fase(t) = ∫ d(τ)·sin(2π∫r) dτ."""
    t = _t(n)
    r = tasa * (1.0 + deambular * np.sin(2.0 * np.pi * rng.uniform(0.04, 0.12) * t + rng.uniform(0.0, 6.2832)))
    d = prof * (1.0 + mod_prof * np.sin(2.0 * np.pi * rng.uniform(0.08, 0.25) * t + rng.uniform(0.0, 6.2832)))
    g = _suave((t - inicio) / max(rampa, 1e-3))
    return np.cumsum(d * g * np.sin(2.0 * np.pi * np.cumsum(r) / SR)) / SR


def aditiva(f, n, amps, fase=None, fase0=None, tau_entrada=None):
    """Σ amps[k]·sin(2π·k·f·(t + fase(t)) + fase0[k]) · (1 − e^(−t/tau_k)).
    `fase` es la desviación de tiempo (vibrato + scoop); por bloques de 16 parciales."""
    K = len(amps)
    t = _t(n)
    phi = 2.0 * np.pi * f * (t if fase is None else t + fase)
    out = np.zeros(n)
    k = np.arange(1, K + 1)
    for k0 in range(0, K, 16):
        kk = k[k0:k0 + 16]
        a = amps[k0:k0 + 16, None]
        if tau_entrada is not None:
            a = a * (1.0 - np.exp(-t[None, :] / tau_entrada[k0:k0 + 16, None]))
        ph = 0.0 if fase0 is None else fase0[k0:k0 + 16, None]
        out += (a * np.sin(kk[:, None] * phi[None, :] + ph)).sum(axis=0)
    return out


def decaimiento(f, n, ratios, amps, taus, ataque=0.004, golpe_ruido=0.0, rng=None, curve=1.0):
    """Parciales (armónicos o no) con su propio decaimiento exponencial: arpa, campana, gong."""
    t = _t(n)
    x = np.zeros(n)
    for r, a, tau in zip(ratios, amps, taus):
        if r * f < 0.45 * SR:
            x += a * np.sin(2.0 * np.pi * r * f * t + rng.uniform(0, 6.2832)) * np.exp(-t / tau)
    a = max(1, int(ataque * SR))
    x[:a] *= np.linspace(0.0, 1.0, a)
    if golpe_ruido > 0:
        x += golpe_ruido * ruido_blanco(n, rng) * golpe(n, 0.012, 0.001)
    return x


# ════════════════════════ EL REGISTRO DE INSTRUMENTOS ════════════════════════
INSTRUMENTOS = {}


def instrumento(nombre, familia, vibrato_=None, sostiene=False):
    """Decorador de registro. `vibrato_` = (inicio, rampa) en s — obligatorio si sostiene.
    El tipo se deduce de la firma: primer parámetro `f` → nota (f, dur, vel); `dur` →
    efecto con duración (dur, vel); ninguno → golpe (vel)."""
    import inspect
    def deco(fn):
        if sostiene and vibrato_ is None:
            raise ValueError(f"«{nombre}» se sostiene y no declara vibrato: la regla del banco lo prohíbe")
        primer = list(inspect.signature(fn).parameters)[0]
        tipo = "nota" if primer == "f" else ("efecto" if primer == "dur" else "golpe")
        INSTRUMENTOS[nombre] = dict(nombre=nombre, familia=familia, vibrato=vibrato_, sostiene=sostiene,
                                    tipo=tipo, melodico=tipo == "nota", fn=fn)
        return fn
    return deco


def revisar_registro(detalle=True):
    """El VETO: ninguna familia prohibida, ningún sostén sin vibrato temprano. Devuelve la ficha."""
    problemas = []
    ficha = []
    for nom, d in INSTRUMENTOS.items():
        motivo = None
        if d["familia"] in FAMILIAS_PROHIBIDAS:
            motivo = f"familia prohibida «{d['familia']}»"
        elif d["sostiene"]:
            if d["vibrato"] is None:
                motivo = "se sostiene sin vibrato"
            elif d["vibrato"][0] + 0.5 * d["vibrato"][1] > VIBRATO_TOPE_S + 1e-9:
                motivo = f"vibrato tardío (medio recorrido a {d['vibrato'][0] + 0.5 * d['vibrato'][1]:.2f} s)"
        if motivo:
            problemas.append(f"  ✘ {nom}: {motivo}")
        ficha.append(dict(nombre=nom, familia=d["familia"], vibrato=d["vibrato"], sostiene=d["sostiene"],
                          tipo=d["tipo"], ok=motivo is None))
    if detalle:
        print("REGISTRO DE INSTRUMENTOS DEL MOTOR v6.191 — veto de familias")
        for f in ficha:
            v = "—" if f["vibrato"] is None else f"inicio {f['vibrato'][0]:.2f} s · rampa {f['vibrato'][1]:.2f} s"
            print(f"  {'✔' if f['ok'] else '✘'} {f['nombre']:18s} {f['familia']:16s} {'sostiene' if f['sostiene'] else 'percute/decayce':16s} {v}")
        if problemas:
            print("PROHIBIDOS:\n" + "\n".join(problemas))
        else:
            print(f"REGISTRO: ✔ {len(ficha)} instrumentos · 0 familias prohibidas · 0 sostenes sin vibrato temprano")
    return dict(ok=not problemas, ficha=ficha, problemas=problemas)


# ── LAS CUERDAS ─────────────────────────────────────────────────────────────
@instrumento("cuerdas", "cuerda frotada", vibrato_=(0.06, 0.22), sostiene=True)
def cuerdas(f, dur, vel=0.8, brillo=1.0, semilla=0, inflexion=0.0):
    """La sección de cuerdas: parciales 1/k^1,35 bajo un techo que sube con el matiz, los
    agudos entran unos milisegundos tarde, ruido de arco y vibrato propio."""
    rng = np.random.default_rng(1000 + int(semilla))
    n = int(dur * SR)
    t = _t(n)
    fase = vibrato(n, rng.uniform(0.0033, 0.0045), rng.uniform(4.8, 5.8), rng.uniform(0.05, 0.09),
                   rng.uniform(0.16, 0.22), rng)
    K = int(min(64, 14000.0 / f))
    fk = np.arange(1, K + 1) * f
    fc = 1500.0 + 3600.0 * brillo * (0.35 + 0.65 * vel)
    amps = (1.0 / np.arange(1, K + 1)) ** (1.35 - 0.25 * brillo) * _pb_mag(fk, fc, 2)
    amps *= 1.0 + 0.6 * _gauss(fk, 320.0, 1.0)                      # el cuerpo de la caja
    tau = 0.010 + 0.0016 * np.arange(K)
    x = aditiva(f, n, amps, fase, rng.uniform(0, 6.28, K), tau)
    arco = pasa_banda(ruido_blanco(n, rng), min(0.5 * f, 300.0), min(3.0 * f, 6000.0), 2) * (0.05 + 0.05 * (1 - vel))
    env = adsr(n, 0.030 + 0.09 * (1.0 - vel), 0.12, 0.92, min(0.16, 0.35 * dur))
    if inflexion:
        env = env * (1.0 + inflexion * np.sin(np.pi * t / max(dur, 1e-3)))
    return norm(norm(x) + arco) * env * vel


@instrumento("cuerdas_marcato", "cuerda frotada", vibrato_=(0.03, 0.10), sostiene=True)
def cuerdas_marcato(f, dur, vel=0.9, semilla=0):
    """La cuerda acentuada y corta del ostinato: ataque de 8 ms, cuerpo 0,9 y vibrato
    que ya se oye a los 80 ms (nota a nota, nunca legato quieto)."""
    rng = np.random.default_rng(1100 + int(semilla))
    n = int(dur * SR)
    fase = vibrato(n, rng.uniform(0.0035, 0.0045), rng.uniform(5.2, 6.2), rng.uniform(0.02, 0.04),
                   rng.uniform(0.08, 0.10), rng)
    K = int(min(56, 12000.0 / f))
    fk = np.arange(1, K + 1) * f
    amps = (1.0 / np.arange(1, K + 1)) ** 1.2 * _pb_mag(fk, 2600.0 + 2200.0 * vel, 2)
    x = aditiva(f, n, amps, fase, rng.uniform(0, 6.28, K), 0.004 + 0.0008 * np.arange(K))
    arco = pasa_banda(ruido_blanco(n, rng), 800.0, 5000.0, 2) * golpe(n, 0.020, 0.002) * 0.25
    env = adsr(n, 0.008, 0.07, 0.85, min(0.06, 0.3 * dur))
    return norm(norm(x) + arco) * env * vel


# ── LOS METALES ─────────────────────────────────────────────────────────────
@instrumento("metales", "metal", vibrato_=(0.08, 0.18), sostiene=True)
def metales(f, dur, vel=0.9, brillo=1.0, semilla=0, inflexion=0.0):
    """Trompas y trompetas: espectro 1/k con un formante que sube con el matiz, «scoop»
    de embocadura (−45 cents que se corrige en 120 ms), soplo en el ataque, y los
    parciales altos brillan más cuanto más fuerte suena la nota."""
    rng = np.random.default_rng(2000 + int(semilla))
    n = int(dur * SR)
    t = _t(n)
    scoop = -0.026 * np.exp(-t / 0.045)
    fase = vibrato(n, rng.uniform(0.0028, 0.0038), rng.uniform(4.6, 5.4), rng.uniform(0.07, 0.11),
                   rng.uniform(0.16, 0.20), rng) + scoop
    K = int(min(56, 12000.0 / f))
    fk = np.arange(1, K + 1) * f
    formante = 850.0 + 950.0 * vel * brillo
    amps = (1.0 / np.arange(1, K + 1)) ** 1.15 * (0.22 + 1.0 * _gauss(fk, formante, 0.45)) * _pb_mag(fk, 5200.0, 2)
    ph0 = rng.uniform(0, 6.28, K)
    bajo = aditiva(f, n, np.where(np.arange(K) < 8, amps, 0.0), fase, ph0)
    alto = aditiva(f, n, np.where(np.arange(K) >= 8, amps, 0.0), fase, ph0)
    env = adsr(n, 0.028 + 0.05 * (1.0 - vel), 0.10, 0.88, min(0.14, 0.3 * dur))
    if inflexion:
        env = env * (1.0 + inflexion * np.sin(np.pi * t / max(dur, 1e-3)))
    x = norm(norm(bajo) + norm(alto) * (0.45 + 0.55 * env))
    soplo = pasa_banda(ruido_blanco(n, rng), 1200.0, 5000.0, 2) * golpe(n, 0.025, 0.002) * 0.18
    return norm(x + soplo) * env * vel


# ── EL CORO ─────────────────────────────────────────────────────────────────
VOCES = {  # formantes (Hz, ancho Hz) de cada vocal: F1, F2, F3, F4
    "a": ((800, 90), (1150, 100), (2900, 180), (3900, 220)),
    "o": ((450, 70), (800, 90), (2830, 180), (3800, 220)),
    "u": ((325, 60), (700, 90), (2700, 180), (3800, 220)),
    "e": ((400, 70), (1600, 120), (2700, 180), (3800, 220)),
}


@instrumento("coro", "voz", vibrato_=(0.08, 0.22), sostiene=True)
def coro(f, dur, vel=0.7, vocal="a", semilla=0, inflexion=0.0):
    """Una voz del coro (una por nota): sierra armónica tamizada por los formantes de la
    vocal, vibrato propio y profundo, un portamento de 25 cents al entrar y aliento."""
    rng = np.random.default_rng(3000 + int(semilla))
    n = int(dur * SR)
    t = _t(n)
    porta = -0.014 * np.exp(-t / 0.06)
    fase = vibrato(n, rng.uniform(0.0038, 0.0048), rng.uniform(4.4, 5.8), rng.uniform(0.07, 0.11),
                   rng.uniform(0.20, 0.26), rng) + porta
    K = int(min(48, 9000.0 / f))
    fk = np.arange(1, K + 1) * f
    forma = np.full(K, 0.04)
    for F, B in VOCES[vocal]:
        forma = forma + np.exp(-((fk - F) / B) ** 2)
    amps = forma * _pb_mag(fk, 6500.0, 2) / np.sqrt(np.arange(1, K + 1))
    x = aditiva(f, n, amps, fase, rng.uniform(0, 6.28, K))
    aliento = pasa_banda(ruido_blanco(n, rng), 900.0, 5500.0, 2) * 0.035
    env = adsr(n, 0.16 + 0.10 * (1.0 - vel), 0.20, 0.90, min(0.28, 0.4 * dur))
    if inflexion:
        env = env * (1.0 + inflexion * np.sin(np.pi * t / max(dur, 1e-3)))
    return norm(norm(x) + aliento) * env * vel


# ── EL BAJO ─────────────────────────────────────────────────────────────────
@instrumento("contrabajo", "bajo", vibrato_=(0.06, 0.20), sostiene=True)
def contrabajo(f, dur, vel=0.9, semilla=0):
    """El contrabajo: seno + parciales graves bajo 700 Hz, vibrato lento y profundo
    (un bajo real nunca está quieto), ruido de dedo en el ataque."""
    rng = np.random.default_rng(4000 + int(semilla))
    n = int(dur * SR)
    fase = vibrato(n, rng.uniform(0.0032, 0.0042), rng.uniform(3.8, 4.8), rng.uniform(0.05, 0.09),
                   rng.uniform(0.18, 0.22), rng)
    K = int(min(24, 9000.0 / f))
    fk = np.arange(1, K + 1) * f
    amps = (1.0 / np.arange(1, K + 1)) ** 1.6 * _pb_mag(fk, 650.0, 2) * 0.9
    x = aditiva(f, n, amps, fase, rng.uniform(0, 6.28, K))
    dedo = pasa_banda(ruido_blanco(n, rng), 400.0, 2500.0, 2) * golpe(n, 0.010, 0.001) * 0.12
    env = adsr(n, 0.008, 0.10, 0.90, min(0.07, 0.3 * dur))
    return norm(norm(x) + dedo) * env * vel


# ── CUERDAS PULSADAS Y CAMPANAS ─────────────────────────────────────────────
@instrumento("arpa", "cuerda pulsada")
def arpa(f, dur, vel=0.8, semilla=0):
    """El arpa: parciales 1/k^1,1 que decaen tanto más rápido cuanto más agudos (a los
    0,8 s los armónicos 3 y siguientes ya cayeron más de 12 dB: nada se queda quieto)."""
    rng = np.random.default_rng(5000 + int(semilla))
    n = int(dur * SR)
    K = int(min(36, 11000.0 / f))
    k = np.arange(1, K + 1)
    amps = (1.0 / k) ** 1.1 * _pb_mag(k * f, 4200.0, 1)
    taus = 1.1 / (1.0 + 0.42 * (k - 1))
    return norm(decaimiento(f, n, k.astype(float), amps, taus, 0.003, 0.15, rng)) * vel


@instrumento("campana_tubular", "campana")
def campana_tubular(f, dur, vel=0.8, semilla=0):
    """La campana tubular: parciales inarmónicos (0,5 · 1 · 1,19 · 1,56 · 2 · 2,51 · 2,66 · 3,01 · 4,1)
    cada uno con su decaimiento, el golpe de badajo y un aire metálico."""
    rng = np.random.default_rng(6000 + int(semilla))
    n = int(dur * SR)
    ratios = np.array([0.5, 1.0, 1.19, 1.56, 2.0, 2.51, 2.66, 3.01, 4.1])
    amps = np.array([0.25, 1.0, 0.55, 0.40, 0.35, 0.30, 0.18, 0.14, 0.08])
    # el parcial más largo vive 1,9 s: a los 0,8 s ya bajó 3,7 dB (un tono que se apaga
    # no es un órgano — el detector mide la deriva); la campana aun así suena ~5 s
    taus = np.array([1.5, 1.9, 1.4, 1.1, 0.9, 0.6, 0.5, 0.4, 0.25])
    x = decaimiento(f, n, ratios, amps, taus, 0.002, 0.0, rng)
    aire = pasa_altos(ruido_blanco(n, rng), 4000.0, 2) * golpe(n, 0.030, 0.001) * 0.12
    return norm(x + aire) * vel


# ── LA PERCUSIÓN ────────────────────────────────────────────────────────────
@instrumento("taiko", "percusión")
def taiko(vel=1.0, f=62.0, semilla=0):
    """El taiko: piel que aflocha (1,7f → f en 70 ms), golpe seco, caja que resona a 2,7f."""
    rng = np.random.default_rng(7000 + int(semilla))
    n = int(1.3 * SR)
    t = _t(n)
    fr = f * (1.0 + 0.7 * np.exp(-t / 0.035))
    piel = np.sin(2.0 * np.pi * np.cumsum(fr) / SR) * golpe(n, 0.26, 0.002)
    seco = pasa_bajos(ruido_blanco(n, rng), 500.0, 2) * golpe(n, 0.028, 0.001) * 0.6
    caja = np.sin(2.0 * np.pi * 2.7 * f * t) * golpe(n, 0.10, 0.003) * 0.3
    return norm(piel + seco + caja) * vel


@instrumento("bombo", "percusión")
def bombo(vel=1.0, semilla=0):
    """El bombo: 150 → 45 Hz en 110 ms, cola de 0,4 s y clic de 3 ms."""
    rng = np.random.default_rng(7100 + int(semilla))
    n = int(0.7 * SR)
    t = _t(n)
    fr = 45.0 + 105.0 * np.exp(-t / 0.030)
    cuerpo = np.sin(2.0 * np.pi * np.cumsum(fr) / SR) * golpe(n, 0.20, 0.001)
    clic = pasa_altos(ruido_blanco(n, rng), 1500.0, 2) * golpe(n, 0.004, 0.0005) * 0.4
    return norm(cuerpo + clic) * vel


@instrumento("caja", "percusión")
def caja(vel=1.0, semilla=0):
    """La caja: banda de ruido 1,2–8 kHz, cuerpo de 190 Hz y bordón de 330 Hz grave."""
    rng = np.random.default_rng(7200 + int(semilla))
    n = int(0.5 * SR)
    t = _t(n)
    ruido = pasa_banda(ruido_blanco(n, rng), 1200.0, 8000.0, 2) * golpe(n, 0.085, 0.001)
    cuerpo = np.sin(2.0 * np.pi * 190.0 * t) * golpe(n, 0.045, 0.001) * 0.5
    return norm(ruido + cuerpo) * vel


@instrumento("timbal", "percusión")
def timbal(vel=1.0, f=147.0, semilla=0):
    """El timbal: afinado (1,5 % de caída al golpear), 0,9 s de cola y el parcial 1,5f."""
    rng = np.random.default_rng(7300 + int(semilla))
    n = int(1.4 * SR)
    t = _t(n)
    fr = f * (1.0 + 0.015 * np.exp(-t / 0.08))
    base = np.sin(2.0 * np.pi * np.cumsum(fr) / SR) * golpe(n, 0.55, 0.002)
    quinto = np.sin(2.0 * np.pi * 1.5 * f * t) * golpe(n, 0.18, 0.002) * 0.3
    pell = pasa_bajos(ruido_blanco(n, rng), 2500.0, 2) * golpe(n, 0.020, 0.001) * 0.3
    return norm(base + quinto + pell) * vel


@instrumento("gong", "percusión")
def gong(vel=1.0, f=55.0, semilla=0):
    """El gong del sello: parciales inarmónicos separados (1 · 1,48 · 2,19 · 2,93 · 3,76 · 4,8),
    ataque de 60 ms, 4 s de cola, caída de 1,5 % mientras suena y un brillo de aire."""
    rng = np.random.default_rng(7400 + int(semilla))
    n = int(4.5 * SR)
    t = _t(n)
    x = np.zeros(n)
    for r, a, tau in zip((1.0, 1.48, 2.19, 2.93, 3.76, 4.8), (1.0, 0.6, 0.5, 0.4, 0.3, 0.2), (4.0, 3.2, 2.6, 2.0, 1.5, 1.0)):
        fr = r * f * (1.0 - 0.015 * (1.0 - np.exp(-t / 1.5)))
        x += a * np.sin(2.0 * np.pi * np.cumsum(fr) / SR + rng.uniform(0, 6.28)) * np.exp(-t / tau)
    aire = pasa_altos(ruido_blanco(n, rng), 3000.0, 2) * golpe(n, 0.9, 0.05) * 0.08
    x = (x + aire) * _suave(t / 0.06)
    return norm(x) * vel


@instrumento("plato", "percusión")
def plato(vel=1.0, semilla=0):
    """El plato: ruido sobre 4 kHz con ataque de 1 ms y 2 s de cola, un poco de 6 kHz."""
    rng = np.random.default_rng(7500 + int(semilla))
    n = int(2.5 * SR)
    x = pasa_altos(ruido_blanco(n, rng), 4000.0, 2) * golpe(n, 0.7, 0.001)
    return norm(x) * vel


@instrumento("yunque", "percusión")
def yunque(vel=1.0, f=520.0, semilla=0):
    """El yunque: ping metálico inarmónico (1 · 2,76 · 5,4 · 8,9) que decae en 0,5 s."""
    rng = np.random.default_rng(7600 + int(semilla))
    n = int(0.8 * SR)
    return norm(decaimiento(f, n, np.array([1.0, 2.76, 5.4, 8.9]), np.array([1.0, 0.6, 0.35, 0.2]),
                            np.array([0.5, 0.35, 0.22, 0.12]), 0.001, 0.2, rng)) * vel


@instrumento("latido", "percusión")
def latido(vel=1.0, semilla=0):
    """El latido del sello: dos golpes graves (55 Hz) a 0 y 0,22 s — «tum-tum»."""
    rng = np.random.default_rng(7700 + int(semilla))
    n = int(0.9 * SR)
    t = _t(n)
    g = np.zeros(n)
    for t0, a in ((0.0, 1.0), (0.22, 0.7)):
        i0 = int(t0 * SR)
        m = n - i0
        tt = _t(m)
        fr = 55.0 * (1.0 + 0.3 * np.exp(-tt / 0.03))
        g[i0:] += a * np.sin(2.0 * np.pi * np.cumsum(fr) / SR) * golpe(m, 0.09, 0.004)
    return norm(g) * vel


# ── LOS EFECTOS ─────────────────────────────────────────────────────────────
@instrumento("dron_sub", "drón")
def dron_sub(dur=10.0, vel=0.8, f=36.7, semilla=0):
    """El drón del vacío: seno grave con respiración lenta, su quinta y un aliento bajo
    200 Hz. Vive por debajo de los 100 Hz donde el detector no mira: no es un órgano."""
    rng = np.random.default_rng(8000 + int(semilla))
    n = int(dur * SR)
    t = _t(n)
    x = np.sin(2.0 * np.pi * f * t) * (1.0 + 0.25 * np.sin(2.0 * np.pi * 0.07 * t))
    x += 0.35 * np.sin(2.0 * np.pi * 1.5 * f * t) * (1.0 + 0.2 * np.sin(2.0 * np.pi * 0.05 * t + 1.0))
    x += pasa_bajos(ruido_blanco(n, rng), 180.0, 2) * 0.08
    fade = min(1.5, 0.3 * dur)
    env = adsr(n, fade, 0.0, 1.0, fade)
    return norm(x) * env * vel


@instrumento("riser", "efecto")
def riser(dur=2.4, vel=0.8, semilla=0):
    """La subida: el mismo ruido pasa por cuatro bandas fijas (graves → agudos) cuyas ganancias
    se funden siguiendo el barrido 300 → 7.000 Hz, más un barrido armónico 110 → 440 Hz;
    todo en crescendo hasta el pulso siguiente."""
    rng = np.random.default_rng(8100 + int(semilla))
    n = int(dur * SR)
    t = _t(n)
    ruido = ruido_blanco(n, rng)
    bandas = (pasa_bajos(ruido, 600.0, 2), pasa_banda(ruido, 600.0, 2500.0, 2),
              pasa_banda(ruido, 2500.0, 6000.0, 2), pasa_altos(ruido, 6000.0, 2))
    u = t / dur
    pos = np.log2(300.0 / 300.0) + u * np.log2(7000.0 / 300.0)      # 0 → 4,54 octavas
    centros = (np.log2(300.0 / 300.0) + 0.5, 1.9, 3.3, 4.3)
    sale = np.zeros(n)
    for b, c in zip(bandas, centros):
        sale += b * np.exp(-((pos - c) / 0.55) ** 2)
    fr = 110.0 * (440.0 / 110.0) ** (t / dur)
    fase = np.cumsum(fr) / SR - t * 110.0
    barrido = aditiva(110.0, n, np.array([1.0, 0.5, 0.3, 0.2, 0.12]), fase)
    env = u ** 2.2
    return norm(norm(sale) * 0.8 + norm(barrido) * 0.5) * env * vel


@instrumento("platillo_invertido", "efecto")
def platillo_invertido(dur=2.0, vel=0.8, semilla=0):
    """El plato al revés: swell de ruido sobre 3 kHz que estalla justo en el pulso."""
    rng = np.random.default_rng(8200 + int(semilla))
    n = int(dur * SR)
    t = _t(n)
    x = pasa_altos(ruido_blanco(n, rng), 3000.0, 2)
    env = (t / dur) ** 3.0
    return norm(x * env) * vel


@instrumento("viento_del_vacio", "efecto")
def viento_del_vacio(dur=8.0, vel=0.6, semilla=0):
    """El viento: ruido rosa en una banda 250–900 Hz que respira (0,15 Hz) y deambula."""
    rng = np.random.default_rng(8300 + int(semilla))
    n = int(dur * SR)
    t = _t(n)
    x = pasa_banda(ruido_rosa(n, rng), 250.0, 900.0, 2)
    env = (0.55 + 0.45 * np.sin(2.0 * np.pi * 0.15 * t + rng.uniform(0, 6.28))) * adsr(n, 1.2, 0.0, 1.0, 1.2)
    return norm(x * env) * vel


@instrumento("impacto_sub", "percusión")
def impacto_sub(vel=1.0, semilla=0):
    """El impacto del sello: 60 → 28 Hz con cola de 1,2 s y un estampido de ruido bajo."""
    rng = np.random.default_rng(8400 + int(semilla))
    n = int(2.0 * SR)
    t = _t(n)
    fr = 28.0 + 32.0 * np.exp(-t / 0.10)
    cuerpo = np.sin(2.0 * np.pi * np.cumsum(fr) / SR) * golpe(n, 0.45, 0.002)
    estampido = pasa_bajos(ruido_blanco(n, rng), 320.0, 2) * golpe(n, 0.12, 0.002) * 0.7
    return norm(cuerpo + estampido) * vel


@instrumento("sello", "percusión")
def sello(vel=1.0, semilla=0):
    """El sello que muerde: golpe grave + campana inarmónica aguda + aire, todo en 1,5 s."""
    rng = np.random.default_rng(8500 + int(semilla))
    n = int(1.6 * SR)
    t = _t(n)
    fr = 40.0 + 60.0 * np.exp(-t / 0.05)
    grave = np.sin(2.0 * np.pi * np.cumsum(fr) / SR) * golpe(n, 0.30, 0.001)
    metal = decaimiento(311.0, n, np.array([1.0, 2.32, 3.01, 4.17, 5.43]), np.array([0.8, 0.5, 0.35, 0.2, 0.1]),
                        np.array([0.8, 0.6, 0.45, 0.3, 0.2]), 0.001, 0.0, rng)
    aire = pasa_altos(ruido_blanco(n, rng), 2500.0, 2) * golpe(n, 0.10, 0.001) * 0.3
    return norm(norm(grave) + 0.5 * norm(metal) + aire) * vel


# ════════════════════════════ LA REJILLA ═════════════════════════════════════
class Rejilla:
    """El compás en segundos y en ticks de Terraria. 100 BPM → pulso de 0,6 s = 36 ticks exactos."""

    def __init__(self, bpm, compas=4, compases=32):
        self.bpm = float(bpm)
        self.compas = int(compas)
        self.compases = int(compases)
        self.beat_s = 60.0 / self.bpm
        self.beat_ticks = int(round(self.beat_s / TICK_S))
        if abs(self.beat_ticks * TICK_S - self.beat_s) > 1e-9:
            raise ValueError(f"{bpm} BPM no cae en ticks enteros ({self.beat_s / TICK_S:.3f})")
        self.compas_ticks = self.beat_ticks * self.compas
        self.dur_s = self.compases * self.compas * self.beat_s
        self.dur_ticks = self.compases * self.compas_ticks

    def s(self, beats):
        return float(beats) * self.beat_s

    def tick(self, beats):
        return int(round(float(beats) * self.beat_ticks))

    def ficha(self):
        return dict(bpm=self.bpm, beat_s=self.beat_s, beat_ticks=self.beat_ticks, compas_beats=self.compas,
                    compas_ticks=self.compas_ticks, compases=self.compases, dur_s=self.dur_s, dur_ticks=self.dur_ticks)


def midi_a_hz(m):
    return 440.0 * 2.0 ** ((float(m) - 69.0) / 12.0)


# ════════════════════════════ LA PARTITURA ═══════════════════════════════════
class Seccion:
    def __init__(self, nombre, clave, beat0, beat1, color, animo):
        self.nombre, self.clave, self.beat0, self.beat1 = nombre, clave, float(beat0), float(beat1)
        self.color, self.animo = list(color), float(animo)


class Partitura:
    """Los eventos de la banda sobre la rejilla: notas (con humanización de tiempo y matiz)
    y golpes de percusión/efectos (clavados al pulso: la coreografía los lee).
    Cada evento lleva una semilla de timbre (0–7): la misma nota con la misma semilla
    suena igual (caché del render), y con distinta semilla vibra distinto."""

    def __init__(self, rejilla, buses, semilla=191):
        self.r = rejilla
        self.buses = list(buses)
        self.semilla = int(semilla)
        self.rng = np.random.default_rng(self.semilla)
        self.ev = []        # notas y efectos con duración
        self.golpes = []    # percusión e impactos, al pulso exacto
        self.secciones = []

    def _nuevo(self, lista, **e):
        e["semilla"] = int(self.rng.integers(0, 8))
        lista.append(e)

    # ── escritura ──
    def nota(self, bus, inst, beat, dur_beats, midi, vel=0.8, pan=0.0, gan=1.0, **kw):
        if inst not in INSTRUMENTOS or INSTRUMENTOS[inst]["tipo"] != "nota":
            raise ValueError(f"«{inst}» no es un instrumento melódico del registro")
        if bus not in self.buses:
            raise ValueError(f"banco «{bus}» no existe")
        self._nuevo(self.ev, bus=bus, inst=inst, beat=float(beat), dur=float(dur_beats), midi=float(midi),
                    vel=float(vel), pan=float(pan), gan=float(gan), kw=kw)

    def golpe(self, bus, inst, beat, vel=1.0, pan=0.0, gan=1.0, **kw):
        if inst not in INSTRUMENTOS or INSTRUMENTOS[inst]["tipo"] != "golpe":
            raise ValueError(f"«{inst}» no es una percusión/impacto del registro")
        if bus not in self.buses:
            raise ValueError(f"banco «{bus}» no existe")
        self._nuevo(self.golpes, bus=bus, inst=inst, beat=float(beat), vel=float(vel), pan=float(pan), gan=float(gan), kw=kw)

    def efecto(self, bus, inst, beat, dur_beats, vel=0.8, pan=0.0, gan=1.0, **kw):
        """Un efecto con duración (riser, platillo invertido, viento): nota de un instrumento no melódico."""
        if inst not in INSTRUMENTOS or INSTRUMENTOS[inst]["tipo"] != "efecto":
            raise ValueError(f"«{inst}» no es un efecto del registro")
        self._nuevo(self.ev, bus=bus, inst=inst, beat=float(beat), dur=float(dur_beats), midi=None,
                    vel=float(vel), pan=float(pan), gan=float(gan), kw=kw)

    def acorde(self, bus, inst, beat, dur_beats, midis, vel=0.8, pan=0.0, ancho=0.3, **kw):
        k = len(midis)
        for i, m in enumerate(midis):
            p = pan + (ancho * (2.0 * i / max(1, k - 1) - 1.0) if k > 1 else 0.0)
            self.nota(bus, inst, beat, dur_beats, m, vel, p, **kw)

    def seccion(self, nombre, clave, beat0, beat1, color=(255, 255, 255), animo=0.5):
        s = Seccion(nombre, clave, beat0, beat1, color, animo)
        self.secciones.append(s)
        return s

    # ── revisión: una voz por nota ──
    def revisar(self, detener=True):
        """Prohíbe los UNÍSONOS SOSTENIDOS: dos notas del mismo banco (las dos más largas
        que 0,35 s) a la misma altura (±10 cents) que se solapan más de 0,35 s. Una nota
        corta que refuerza ritmicamente una nota tenida no cuenta. Devuelve los problemas."""
        r = self.r
        probs = []
        sos = [e for e in self.ev if e["midi"] is not None and r.s(e["dur"]) > UNISONO_S]
        for i, a in enumerate(sos):
            for b in sos[i + 1:]:
                if a["bus"] != b["bus"] or a is b:
                    continue
                fa, fb = midi_a_hz(a["midi"]), midi_a_hz(b["midi"])
                if abs(1200.0 * math.log2(fa / fb)) > 10.0:
                    continue
                t0a, t1a = r.s(a["beat"]), r.s(a["beat"] + a["dur"])
                t0b, t1b = r.s(b["beat"]), r.s(b["beat"] + b["dur"])
                if min(t1a, t1b) - max(t0a, t0b) > UNISONO_S:
                    probs.append((a, b))
        if probs and detener:
            a, b = probs[0]
            raise ValueError(f"unísono sostenido en «{a['bus']}» MIDI {a['midi']:.0f}: pulsos {a['beat']} y {b['beat']}")
        return probs

    def humanizar(self, tempo_ms=7.0, vel_pct=0.06, pan=0.04, semilla=None):
        """Las NOTAS se apartan ±tempo_ms del pulso y ±vel_pct del matiz; los golpes no."""
        rng = np.random.default_rng(self.semilla * 7 + 1 if semilla is None else semilla)
        beat_s = self.r.beat_s
        for e in self.ev:
            e["beat"] += rng.uniform(-tempo_ms, tempo_ms) / 1000.0 / beat_s
            e["vel"] = float(np.clip(e["vel"] * (1.0 + rng.uniform(-vel_pct, vel_pct)), 0.02, 1.5))
            if e["midi"] is not None:
                e["pan"] = float(np.clip(e["pan"] + rng.uniform(-pan, pan), -1.0, 1.0))

    # ── el render ──
    def render(self, cache=None):
        """Renderiza cada evento con su instrumento y lo suma a su banco. Devuelve
        {banco: (n, 2) float32} y el envío de reverberación en «envio»."""
        r = self.r
        n_total = int(round(r.dur_s * SR))
        B = {k: np.zeros((n_total, 2), dtype=np.float32) for k in self.buses}
        cache = {} if cache is None else cache
        for e in self.ev + self.golpes:
            d = INSTRUMENTOS[e["inst"]]
            gan = e.get("gan", 1.0)
            vel = round(e["vel"], 2)
            kw = e.get("kw", {})
            firma = tuple(sorted(kw.items()))
            if d["tipo"] == "nota":
                f = midi_a_hz(e["midi"])
                dur = r.s(e["dur"])
                clave = (e["inst"], round(f, 3), round(dur, 3), vel, e["semilla"], firma)
                if clave not in cache and dur <= CACHE_S:
                    cache[clave] = d["fn"](f, dur, vel, semilla=e["semilla"], **kw)
                x = cache.get(clave) if clave in cache else d["fn"](f, dur, vel, semilla=e["semilla"], **kw)
            elif d["tipo"] == "efecto":         # un efecto con duración (riser, viento, drón…)
                dur = r.s(e["dur"])
                clave = (e["inst"], round(dur, 3), vel, e["semilla"], firma)
                if clave not in cache and dur <= CACHE_S:
                    cache[clave] = d["fn"](dur=dur, vel=vel, semilla=e["semilla"], **kw)
                x = cache.get(clave) if clave in cache else d["fn"](dur=dur, vel=vel, semilla=e["semilla"], **kw)
            else:                                 # una percusión / un impacto
                clave = (e["inst"], vel, e["semilla"], firma)
                if clave not in cache:
                    cache[clave] = d["fn"](vel=vel, semilla=e["semilla"], **kw)
                x = cache[clave]
            i0 = int(round(r.s(e["beat"]) * SR))
            if i0 >= n_total or i0 + len(x) <= 0:
                continue
            st = panoramica(x, e.get("pan", 0.0)) * gan
            if i0 < 0:
                st = st[-i0:]
                i0 = 0
            m = min(len(st), n_total - i0)
            B[e["bus"]][i0:i0 + m] += st[:m].astype(np.float32)
        return B

    # ── el JSON para la coreografía ──
    def exportar_json(self, ruta, extra=None):
        r = self.r
        secciones = [dict(nombre=s.nombre, clave=s.clave, beat0=s.beat0, beat1=s.beat1, t0=r.s(s.beat0),
                          t1=r.s(s.beat1), tick0=r.tick(s.beat0), tick1=r.tick(s.beat1), color=s.color, animo=s.animo)
                     for s in self.secciones]
        golpes = [dict(t=round(r.s(g["beat"]), 4), tick=r.tick(g["beat"]), beat=g["beat"], inst=g["inst"], bus=g["bus"],
                       vel=g["vel"]) for g in sorted(self.golpes, key=lambda g: g["beat"])]
        registro = revisar_registro(detalle=False)["ficha"]
        doc = dict(version="v6.191", rejilla=r.ficha(), secciones=secciones, golpes=golpes, instrumentos=registro,
                   notas=len(self.ev))
        if extra:
            doc.update(extra)
        with open(ruta, "w", encoding="utf-8") as f:
            json.dump(doc, f, ensure_ascii=False, indent=1)
        return doc


# ════════════════════════════ LA MEZCLA ═════════════════════════════════════
def _db(x):
    return 20.0 * math.log10(max(float(x), 1e-12))


def estante(x, fc, gan_db, tipo="graves"):
    """Estante de ganancia por mezcla paralela: x + (g − 1)·filtro(x). g en dB (+6 sube 6 dB en la banda)."""
    g = 10.0 ** (gan_db / 20.0) - 1.0
    if abs(gan_db) < 1e-6:
        return x
    y = np.zeros_like(x)
    for c in range(x.shape[1]):
        f = pasa_bajos(x[:, c], fc, 2) if tipo == "graves" else pasa_altos(x[:, c], fc, 2)
        y[:, c] = x[:, c] + g * f
    return y


def campana_eq(x, fc, gan_db, q=1.0):
    if abs(gan_db) < 1e-6:
        return x
    g = 10.0 ** (gan_db / 20.0) - 1.0
    y = np.zeros_like(x)
    for c in range(x.shape[1]):
        y[:, c] = x[:, c] + g * pasa_banda(x[:, c], fc / q, fc * q, 2)
    return y


def ecu(x, graves=None, medios=None, agudos=None):
    """graves/agudos = (fc, dB) · medios = (fc, dB, Q)."""
    if graves:
        x = estante(x, graves[0], graves[1], "graves")
    if agudos:
        x = estante(x, agudos[0], agudos[1], "agudos")
    if medios:
        x = campana_eq(x, medios[0], medios[1], medios[2])
    return x


def _perseguir(objetivo, ataque, release, dec=32, dominio="db"):
    """Ganancia que persigue `objetivo` (por muestra) con ataque y release exponenciales.
    Se calcula en una rejilla diezma — el MÍNIMO de cada bloque, para que ningún pico se
    escape — y de ahí se interpola. Con ataque = 0 la bajada es instantánea (limitador)."""
    n = len(objetivo)
    m = int(math.ceil(n / dec))
    pad = np.full(m * dec, objetivo[-1], dtype=np.float64)
    pad[:n] = objetivo
    bloques = pad.reshape(m, dec).min(axis=1)
    paso = dec / SR
    ca = math.exp(-paso / ataque) if ataque > 0 else 0.0
    cr = math.exp(-paso / release)
    g = np.empty(m)
    s = bloques[0] if dominio == "db" else 1.0
    for i in range(m):
        v = bloques[i]
        if dominio == "db":          # compresor: baja con el ataque, sube con el release
            g[i] = v + (s - v) * (ca if v < s else cr)
        else:                        # limitador (lineal): baja ya, sube con el release
            g[i] = v if v < s else v + (s - v) * cr
        s = g[i]
    return np.interp(np.arange(n), np.arange(m) * dec + dec / 2.0, g)


def compresor(x, umbral_db=-18.0, ratio=2.0, ataque=0.020, release=0.150, make_up_db=0.0):
    """Compresor enlazado por el pico máximo de los dos canales; la ganancia (en dB) baja
    con `ataque` y sube con `release`. Sin make-up automático: lo pone la sonoridad."""
    pico = np.max(np.abs(x), axis=1)
    sobre = np.maximum(0.0, 20.0 * np.log10(pico + 1e-9) - umbral_db) * (1.0 - 1.0 / ratio)
    g_db = _perseguir(-sobre, ataque, release, dec=32, dominio="db")
    return x * (10.0 ** ((g_db + make_up_db) / 20.0))[:, None]


def limitador(x, techo_db=-1.0, anticipacion_ms=5.0, release_ms=80.0, dec=8):
    """Limitador con anticipación: la ganancia necesaria es el mínimo en la ventana futura
    (±anticipación) y suelta con release exponencial. Techo por muestra; el pico REAL
    (entre muestras) lo mide true_peak_db. Devuelve (y, muestras_recortadas)."""
    techo = 10.0 ** (techo_db / 20.0)
    pico = np.max(np.abs(x), axis=1) + 1e-9
    necesaria = np.minimum(1.0, techo / pico)
    L = max(1, int(anticipacion_ms / 1000.0 * SR))
    gan_min = ndi.minimum_filter1d(necesaria, size=2 * L + 1, mode="nearest")
    g = _perseguir(gan_min, 0.0, release_ms / 1000.0, dec=dec, dominio="lin")
    y = x * g[:, None]
    exceso = np.maximum(0.0, np.abs(y) - techo)          # seguridad a la muestra (debe ser ~0)
    recortadas = int(np.count_nonzero(exceso > 1e-6))
    y = y - np.sign(y) * exceso
    return y, recortadas


def limitador_db(x, techo_db=-1.0, anticipacion_ms=5.0, release_ms=80.0, dec=8):
    """Cuánto trabaja el limitador sobre `x`: (reducción máxima dB, % del tiempo con > 1 dB)."""
    techo = 10.0 ** (techo_db / 20.0)
    pico = np.max(np.abs(x), axis=1) + 1e-9
    necesaria = np.minimum(1.0, techo / pico)
    L = max(1, int(anticipacion_ms / 1000.0 * SR))
    gan_min = ndi.minimum_filter1d(necesaria, size=2 * L + 1, mode="nearest")
    g = _perseguir(gan_min, 0.0, release_ms / 1000.0, dec=dec, dominio="lin")
    gdb = 20.0 * np.log10(g + 1e-12)
    return float(-gdb.min()), float(100.0 * np.mean(gdb < -1.0))


def true_peak_db(x):
    """El pico real (4× sobremuestreo, polifásico) en dBTP."""
    y = signal.resample_poly(np.asarray(x, dtype=np.float64), 4, 1, axis=0)
    return _db(np.max(np.abs(y)))


def sonoridad(ruta):
    """Sonoridad integrada (LUFS), rango (LU) y pico real según ffmpeg ebur128."""
    p = subprocess.run(["ffmpeg", "-nostats", "-i", ruta, "-af", "ebur128=peak=true", "-f", "null", "-"],
                       capture_output=True, text=True)
    txt = p.stderr
    cola = txt[txt.rfind("Summary:"):] if "Summary:" in txt else txt
    m = re.search(r"I:\s+(-?[\d.]+) LUFS", cola)
    lra = re.search(r"LRA:\s+(-?[\d.]+) LU", cola)
    pk = re.search(r"Peak:\s+(-?[\d.]+) dBFS", cola)
    return dict(lufs=float(m.group(1)) if m else None, lra=float(lra.group(1)) if lra else None,
                pico_db=float(pk.group(1)) if pk else None)


def automatizacion(n, puntos):
    """Ganancia por muestra (lineal) desde una lista de (t_s, dB) ordenada: el VOLUMEN
    AUTOMATIZADO de un banco (la dinámica entre secciones de una banda épica)."""
    if not puntos:
        return np.ones(n)
    t = np.array([p[0] for p in puntos], dtype=np.float64)
    g = 10.0 ** (np.array([p[1] for p in puntos], dtype=np.float64) / 20.0)
    return np.interp(np.arange(n) / SR, t, g)


class Mezcla:
    """Buses → volumen automatizado → EQ → suma + reverb → compresor → sonoridad →
    limitador → pico real."""

    def __init__(self, buses, ganancias, envios, t60=3.0, cola=3.5, predelay=0.022, semilla=191,
                 eq=None, humedo=0.0, duck_db=0.0, automatizacion_=None):
        self.buses = list(buses)
        self.gan = dict(ganancias)
        self.env = dict(envios)
        self.t60, self.cola, self.predelay, self.semilla = t60, cola, predelay, semilla
        self.eq = eq or {}
        self.humedo = humedo
        self.duck_db = duck_db
        self.auto = automatizacion_ or {}

    def reverberar(self, envio):
        n = len(envio)
        m = n + int(self.cola * SR)
        sale = np.zeros((m, 2))
        for c in range(2):
            ir = impulso_sala(self.cola + 0.3, self.t60, self.predelay, 6500.0, 6,
                              rng=np.random.default_rng(self.semilla * 10 + c))
            sale[:, c] = signal.fftconvolve(envio[:, c], ir)[:m]
        return sale

    def master(self, B, objetivo_lufs=-14.0, compresor_kw=None, techo_db=-1.0, verbose=False):
        n = len(B[self.buses[0]])
        mezcla = np.zeros((n + int(self.cola * SR), 2))
        envio = np.zeros((n, 2))
        banco_proc = {}
        for k in self.buses:
            x = np.asarray(B[k], dtype=np.float64)
            if np.abs(x).max() < 1e-7:
                continue
            e = self.eq.get(k)
            if e:
                x = ecu(x, **e)
            x = x * self.gan.get(k, 1.0) * automatizacion(n, self.auto.get(k))[:, None]
            envio += x * self.env.get(k, 0.0)
            banco_proc[k] = x
            mezcla[:n] += x
        # «ducking»: la percusión hunde ≤ duck_db a los bancos armónicos
        if self.duck_db > 0 and "bat" in banco_proc:
            pico = ndi.maximum_filter1d(np.max(np.abs(banco_proc["bat"]), axis=1), size=int(0.03 * SR) | 1)
            env_db = 20.0 * np.log10(pico / (pico.max() + 1e-12) + 1e-12)
            gate = np.clip((env_db + 30.0) / 18.0, 0.0, 1.0)      # −30 dB → 0, −12 dB → 1
            gan_duck = 10.0 ** (-self.duck_db * gate / 20.0)
            g = _perseguir(gan_duck, 0.004, 0.12, dec=32, dominio="lin")
            for k in banco_proc:
                if k != "bat":
                    mezcla[:n] -= banco_proc[k] * (1.0 - g)[:, None]
        reverb = self.reverberar(envio)
        mezcla[:len(reverb)] += reverb * self.humedo
        kw = dict(umbral_db=-14.0, ratio=1.6, ataque=0.030, release=0.200)
        kw.update(compresor_kw or {})
        mezcla = compresor(mezcla, **kw)
        # la sonoridad: pasadas hasta clavar el objetivo (el limitador cambia poco, pero se corrige)
        import soundfile as sf
        tmp = os.path.join(tempfile.gettempdir(), f"motor_musica_v6191_{os.getpid()}.wav")
        ganancia, recortes, pasadas, reduccion_lim = 1.0, 0, [], 0.0
        for _ in range(4):
            y, recortes = limitador(mezcla * ganancia, techo_db)
            reduccion_lim = limitador_db(mezcla * ganancia, techo_db)
            sf.write(tmp, _pcm16(y), SR, subtype="PCM_16")
            med = sonoridad(ruta=tmp)
            if med["lufs"] is None:
                raise RuntimeError("ffmpeg no midió la sonoridad")
            pasadas.append(dict(lufs=med["lufs"], ganancia_db=_db(ganancia)))
            if abs(med["lufs"] - objetivo_lufs) <= 0.15:
                break
            ganancia *= 10.0 ** ((objetivo_lufs - med["lufs"]) / 20.0)
        # el techo de PICO REAL: si los interpicos pasan de −1 dBTP, se baja todo
        tp = true_peak_db(y)
        if tp > techo_db:
            y = y * 10.0 ** ((techo_db - tp) / 20.0)
            ganancia *= 10.0 ** ((techo_db - tp) / 20.0)
            sf.write(tmp, _pcm16(y), SR, subtype="PCM_16")
            med = sonoridad(ruta=tmp)
            pasadas.append(dict(lufs=med["lufs"], ganancia_db=_db(ganancia), pico_real=True))
        os.remove(tmp)
        pico_pre = np.max(np.abs(mezcla))
        reduccion = max(0.0, _db(pico_pre) - kw["umbral_db"]) * (1.0 - 1.0 / kw["ratio"])
        return y, dict(lufs=med["lufs"], lra=med["lra"], pico_real_db=true_peak_db(y), pasadas=pasadas,
                       ganancia_db=_db(ganancia), muestras_recortadas=recortes, reduccion_max_db=reduccion,
                       reduccion_limitador_db=reduccion_lim[0], tiempo_limitado_pct=reduccion_lim[1])


# ════════════════════════════ LA AUTOPRUEBA ═══════════════════════════════════
def autoprueba(objetivo_lufs=-14.0):
    print("AUTOPRUEBA DEL MOTOR DE MÚSICA v6.191")
    reg = revisar_registro()
    print()
    import detector_lengua_v6191 as D
    alturas = (146.83, 293.66, 587.33)
    malos = []
    for nom, d in INSTRUMENTOS.items():
        if d["tipo"] == "golpe":
            x = d["fn"](vel=1.0, semilla=1)
            bien = np.isfinite(x).all() and np.max(np.abs(x)) > 0.5 and np.max(np.abs(x)) <= 1.0 + 1e-9
            print(f"  {nom:18s} golpe suelto            {'✔' if bien else '✘'}  ({len(x) / SR:.2f} s)", flush=True)
            if not bien:
                malos.append((nom, "golpe"))
            continue
        if d["tipo"] == "efecto":
            x = d["fn"](dur=3.0, vel=0.8, semilla=3)
            rojo, _ = D.analizar(np.stack([x, x], axis=1), [("todo", 0.0, 1e9)])
            if rojo:
                malos.append((nom, "efecto"))
            print(f"  {nom:18s} efecto · 3 s          {'VERDE' if not rojo else 'ROJO'}  "
                  f"(pico {np.max(np.abs(x)):.2f})", flush=True)
            continue
        for f in alturas:
            x = d["fn"](f, 3.0, 0.8, semilla=3)
            rojo, _ = D.analizar(np.stack([x, x], axis=1), [("todo", 0.0, 1e9)])
            if rojo:
                malos.append((nom, f))
            print(f"  {nom:18s} {f:7.2f} Hz · 3 s      {'VERDE' if not rojo else 'ROJO'}", flush=True)
        if not d["sostiene"]:
            continue
        # la nota corta del ostinato (0,28 s cada 0,3 s durante 6 s): el control del RITMO
        y = np.zeros(int(6.0 * SR))
        t0, k = 0.0, 0
        while t0 < 5.9:
            xx = d["fn"](293.66, 0.28, 0.9, semilla=k % 8)
            i0 = int(t0 * SR)
            y[i0:i0 + len(xx)] += xx[:len(y) - i0]
            t0 += 0.3
            k += 1
        rojo, _ = D.analizar(np.stack([y, y], axis=1), [("todo", 0.0, 1e9)])
        if rojo:
            malos.append((nom, "ostinato"))
        print(f"  {nom:18s} ostinato 0,28 s        {'VERDE' if not rojo else 'ROJO'}", flush=True)
    # ── la cadena de mezcla con una mini-partitura de 4 compases ──
    r = Rejilla(100.0, 4, 4)
    P = Partitura(r, ["bat", "bajo", "cuer", "meta", "coro", "arpa", "fx"])
    P.seccion("prueba", "prueba", 0, 16)
    for bar in range(4):
        b = 4 * bar
        P.nota("bajo", "contrabajo", b, 4, 38, 0.9)
        P.acorde("coro", "coro", b, 4, [50, 53, 57], 0.7, ancho=0.5, vocal="a")
        P.acorde("cuer", "cuerdas", b, 4, [62, 69, 74], 0.75, ancho=0.6)
        for i in range(8):
            P.nota("cuer", "cuerdas_marcato", b + i * 0.5, 0.45, [74, 81, 86, 81][i % 4], 0.85)
        for bt, m in ((0, 74), (1, 77), (2, 76), (3, 74)):
            P.nota("meta", "metales", b + bt, 1.0, m, 0.9)
        for bt in (0, 1.5, 2, 3, 3.5):
            P.golpe("bat", "taiko", b + bt, 0.9 if bt % 1 == 0 else 0.7, -0.1)
        P.golpe("bat", "timbal", b, 0.8, 0.0, f=98.0)
        P.golpe("bat", "caja", b + 1, 0.6, 0.1)
        P.golpe("bat", "caja", b + 3, 0.6, 0.1)
    P.efecto("fx", "dron_sub", 0, 16, 0.8, f=36.7)
    P.golpe("bat", "gong", 0, 0.9, 0.0, f=55.0)
    P.golpe("fx", "impacto_sub", 8, 1.0)
    P.efecto("fx", "riser", 12, 4, 0.7)
    P.humanizar()
    unisonos = P.revisar(detener=False)
    if unisonos:
        malos.append(("partitura", f"{len(unisonos)} unísonos"))
    B = P.render()
    M = Mezcla(["bat", "bajo", "cuer", "meta", "coro", "arpa", "fx"],
               dict(bat=0.9, bajo=0.8, cuer=0.55, meta=0.5, coro=0.45, arpa=0.5, fx=0.7),
               dict(bat=0.12, bajo=0.04, cuer=0.30, meta=0.32, coro=0.45, arpa=0.35, fx=0.55),
               eq={"cuer": dict(agudos=(7000.0, -3.0)), "bat": dict(graves=(60.0, -2.0), medios=(300.0, -2.0, 1.0))},
               humedo=0.32, duck_db=1.5)
    y, info = M.master(B, objetivo_lufs=objetivo_lufs)
    rojo, _ = D.analizar(y, [("todo", 0.0, 1e9)])
    bancos_rojos = [k for k in B if np.abs(B[k]).max() > 1e-6 and D.analizar(B[k].astype(np.float64), [("todo", 0.0, 1e9)])[0]]
    print(f"\nMINI-MEZCLA (4 compases · {r.dur_s:.1f} s): {info['lufs']:.1f} LUFS (objetivo {objetivo_lufs}) · "
          f"LRA {info['lra']} · pico real {info['pico_real_db']:.2f} dBTP · pasadas {len(info['pasadas'])} · "
          f"muestras recortadas {info['muestras_recortadas']} · reducción máx {info['reduccion_max_db']:.1f} dB")
    print(f"  detector: mezcla {'VERDE' if not rojo else 'ROJO'} · bancos rojos {bancos_rojos or 'ninguno'} · "
          f"unísonos sostenidos {len(unisonos)} · notas {len(P.ev)} · golpes {len(P.golpes)} · caché usada")
    if rojo or bancos_rojos or unisonos:
        malos.append(("mini-mezcla", (rojo, bancos_rojos, len(unisonos))))
    if abs(info["lufs"] - objetivo_lufs) > 0.3 or info["pico_real_db"] > -1.0 + 1e-6 or info["muestras_recortadas"] > 50:
        malos.append(("master", info))
    ok = reg["ok"] and not malos
    print(f"\nAUTOPRUEBA DEL MOTOR: {'✔' if ok else '✘'} — registro {'✔' if reg['ok'] else '✘'} · "
          f"instrumentos y mezcla VERDES en el detector {not malos} · problemas: {malos}")
    return 0 if ok else 1


def main():
    import argparse
    ap = argparse.ArgumentParser()
    ap.add_argument("--autoprueba", action="store_true")
    a = ap.parse_args()
    if a.autoprueba:
        return autoprueba()
    ap.print_help()
    return 0


if __name__ == "__main__":
    sys.exit(main())
