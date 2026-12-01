#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
=============================================================================
 musica_aethonsellado_v6190.py — «AETHON SELLADO», LA BANDA SONORA DEL JEFE
=============================================================================
 LA LETRA: «la banda sonora de Aethon Sellado se siente muy chillona a
 mitad, regenera la banda sonora del jefe y mejorala» + «mejora nuestra
 herramienta para crear musica».

 QUÉ CAMBIA contra la v6.189 (la pista de 180 s): la pista NUEVA de 90 s
 compuesta con EL MOTOR MEJORADO v6.190:
   · SECCIONES CON MARCAS DE TIEMPO (motor): 5 secciones declaradas con
     Seccion(nombre, t_inicio, t_fin, caracter, brillo) — exportadas al
     JSON musica_aethonsellado_v6189.json como
     [{nombre, t_inicio, t_fin, caracter, brillo}]: EL CONTRATO CON LA
     COREOGRAFÍA (el jefe sincroniza sus fases con esas marcas).
   · CONTROL DE BRILLO ESPECTRAL POR SECCIÓN (motor · aplicar_brillo):
     el desarrollo oscuro (32,5–60 s — DONDE CHILLABA LA VIEJA) declara
     brillo 0,10 → sus parciales agudos caen ~10 dB antes de mezclar.
     El chillido de la v6.189 venía de los gritos/risers que barrían
     hasta 8.000 Hz y del ostinato brillante: aquí NADA barre por
     encima de ~3.200 Hz y el ostinato suena oscuro.
   · CURVAS DE DINÁMICA (motor · curva_dinamica): nodos (t, dB) con
     interpolación monótona — crescendo al clímax y caída al vacío.
   · ANTI-CHILLIDO (motor · picos_agudos_db): la energía > 5 kHz vs
     total por ventanas de 2 s debe quedar < −18 dB en TODAS.

 LA ESTRUCTURA (96 BPM · compás 2,5 s · 4/4 · Re frigio/menor · 36 compases
 = 90,000 s exactos):
   Intro ominosa     0–12,5 s   compases  0– 5   dron sub D1 + cuerdas graves disonantes (2ª m + tritono) + campana inharmónica + latido
   Sujeto épico     12,5–32,5   compases  5–13   EL TEMA en metales/órgano, taiko marcial, ostinato oscuro, coro
   Desarrollo oscuro 32,5–60     compases 13–24   brillo 0,10: pad grave, coro lejano, pulsos 7:5:3, campanas, grito tenue
   Clímax épico     60–80       compases 24–32   tutti: metales a 3 octavas + coro ff + timbales + doble bombo → cadencia a Re
   Final: el vacío  80–90       compases 32–36   caída al vacío: sub 55→28 Hz, eco de campana, coro apagándose

 Síntesis: LA FORJA (forja_sonido_v6189) + EL MOTOR v6.190.
 Salida: AethonMod/Music/AethonSellado.ogg (REEMPLAZA) +
         download/Musica_AethonSellado_v6.190.wav + JSON con secciones.
 USO: python3 tools/musica_aethonsellado_v6190.py [--q 8]
=============================================================================
"""
import os, sys, json, math, subprocess, argparse, time
import numpy as np
from scipy import signal as sps
from scipy.ndimage import maximum_filter1d

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
RAIZ = os.path.dirname(AQUI)
from forja_sonido_v6189 import (SR, seno, sierra, cuadrada, triangulo, campana, ruido_blanco,
                                ruido_pardo, adsr, golpe, ventana, pasa_bajos, pasa_altos, pasa_banda,
                                filtro_variable, panoramica, tanh, impulso_sala, _pcm16)
from motor_musica_v6190 import (Seccion, partitura_secciones, exportar_secciones_json,
                                aplicar_brillo, curva_dinamica, picos_agudos_db, curva_brillo_valores)

# ── LA REJILLA ────────────────────────────────────────────────────────────
BPM = 96.0
BEAT = 60.0 / BPM            # 0,625 s
BAR = 4 * BEAT               # 2,5 s
N_BARS = 36
DUR = N_BARS * BAR           # 90,000 s
N = int(round(DUR * SR))
RNG = np.random.default_rng(6190)

# ── LAS SECCIONES (motor v6.190 · el contrato con la coreografía) ─────────
SECCIONES = [
    Seccion("intro_ominosa", 0.0, t_fin=12.5, brillo=0.15,
            caracter="ominosa: dron sub D1, cuerdas graves disonantes, campana inharmónica, latido"),
    Seccion("sujeto_epico", 12.5, t_fin=32.5, brillo=0.62,
            caracter="heroico: el tema en metales y órgano, taiko marcial, ostinato oscuro, coro"),
    Seccion("desarrollo_oscuro", 32.5, t_fin=60.0, brillo=0.10,
            caracter="horror cósmico: pad grave, coro lejano, pulsos irregulares 7:5:3, grito tenue"),
    Seccion("climax_epico", 60.0, t_fin=80.0, brillo=0.72,
            caracter="tutti: metales a 3 octavas, coro ff, timbales, doble bombo, cadencia a Re"),
    Seccion("final_vacio", 80.0, t_fin=90.0, brillo=0.18,
            caracter="caída al vacío: sub 55→28 Hz, eco de campana inharmónica, coro apagándose"),
]

# ── LA CURVA DE DINÁMICA (motor v6.190 · nodos (t, dB)) ───────────────────
DINAMICA = [(0.0, -8.0), (10.5, -4.5), (12.5, -1.5), (31.5, -1.0), (33.5, -4.0),
            (50.0, -3.0), (57.0, 0.5), (60.0, 1.5), (77.0, 1.5), (79.5, -1.5),
            (82.0, -5.0), (86.0, -9.0), (89.9, -12.5)]


def tb(barra, beat=0.0):
    return barra * BAR + beat * BEAT


def nf(m):
    return 440.0 * 2.0 ** ((m - 69) / 12.0)


def _rms(x):
    return float(np.sqrt(np.mean(np.asarray(x) ** 2))) + 1e-12


def norm(x, modo="pico"):
    x = np.asarray(x, dtype=np.float64)
    return x / (np.abs(x).max() if modo == "pico" else _rms(x) + 1e-12)


def env_tramos(puntos, suavizado=0.8):
    """Envolvente por tramos (t, valor) sobre N muestras, difuminada."""
    ts = np.array([p[0] for p in puntos], float)
    vs = np.array([p[1] for p in puntos], float)
    e = np.interp(np.arange(N) / SR, ts, vs)
    k = max(3, int(suavizado * SR)) | 1
    g = np.exp(-0.5 * ((np.arange(k) - k // 2) / (k / 6.0)) ** 2)
    g /= g.sum()
    return np.convolve(np.pad(e, k // 2, mode="edge"), g, mode="same")[k // 2:k // 2 + N]


# ── LA PISTA (buses estéreo lineales) ─────────────────────────────────────
ENVIOS = dict(bat=0.10, bajo=0.0, meta=0.30, cuer=0.30, coro=0.40, fx=0.55)


class Pista:
    def __init__(self):
        self.b = {k: np.zeros((N, 2), dtype=np.float32)
                  for k in ("bat", "bajo", "meta", "cuer", "coro", "fx", "envio")}

    def poner(self, bus, x, t0, pan=0.0, gan=1.0, envio=None):
        x = np.asarray(x, dtype=np.float64)
        if x.ndim == 1:
            x = panoramica(x, pan)
        x = x * gan
        i0 = int(round(t0 * SR))
        if i0 >= N or i0 < 0:
            return
        n = min(len(x), N - i0)          # lineal: lo que se sale, se corta (el fundido final lo tapa)
        env = ENVIOS[bus] if envio is None else envio
        for dst, g in ((self.b[bus], 1.0), (self.b["envio"], env)):
            if g == 0.0:
                continue
            dst[i0:i0 + n] += (x[:n] * g).astype(np.float32)

    def capa(self, bus, st, gan=1.0, envio=None):
        env = ENVIOS[bus] if envio is None else envio
        self.b[bus] += (st * gan).astype(np.float32)
        if env:
            self.b["envio"] += (st * gan * env).astype(np.float32)


P = Pista()

# ═══════════════════ LOS INSTRUMENTOS (la Forja, afinados OSCUROS) ════════
TOPE_SWEEP = 3200.0   # NADA barre por encima de ~3,2 kHz (el chillido de la v6.189)


def taiko(vel=1.0, f=64.0):
    n = int(0.9 * SR); t = np.arange(n) / SR
    f0 = f * RNG.uniform(0.96, 1.04)
    fr = f0 * (1 + 0.9 * np.exp(-t / 0.022))
    x = seno(fr, t) * golpe(n, 0.33, 0.002) + 0.5 * seno(fr * 1.58, t) * golpe(n, 0.07, 0.001)
    x += pasa_bajos(pasa_banda(ruido_blanco(n, RNG), 120, 2200) * golpe(n, 0.045, 0.0005), 3200) * 0.9
    return norm(x) * vel * 0.8


def bombo(vel=1.0):
    n = int(0.45 * SR); t = np.arange(n) / SR
    x = seno(46 + 150 * np.exp(-t / 0.028), t) * golpe(n, 0.20, 0.0015)
    x += pasa_bajos(ruido_blanco(n, RNG), 2800) * golpe(n, 0.004, 0.0003) * 0.5
    return norm(x) * vel


def caja(vel=1.0, tono=185.0):
    n = int(0.28 * SR); t = np.arange(n) / SR
    r = pasa_bajos(pasa_banda(ruido_blanco(n, RNG), 350, 4800) * golpe(n, 0.075, 0.0008), 6000)
    return norm(r + 0.6 * seno(tono, t) * golpe(n, 0.035, 0.001)
                + 0.5 * pasa_banda(ruido_blanco(n, RNG), 1500, 3600) * golpe(n, 0.012)) * vel * 0.8


def timbal(f=73.4, vel=1.0):
    n = int(1.3 * SR); t = np.arange(n) / SR
    fr = f * (1 + 0.06 * np.exp(-t / 0.08))
    x = seno(fr, t) * golpe(n, 0.42, 0.003) + 0.35 * seno(fr * 1.5, t) * golpe(n, 0.18, 0.003)
    x += pasa_banda(ruido_blanco(n, RNG), 80, 900) * golpe(n, 0.03) * 0.5
    return norm(x) * vel * 0.7


def latido(vel=1.0, doble=True):
    n = int(0.75 * SR)

    def thump(off, f0, amp):
        m = n - int(off * SR); tt = np.arange(m) / SR
        g = seno(38 + (f0 - 38) * np.exp(-tt / 0.05), tt) * golpe(m, 0.13, 0.006)
        return g + pasa_bajos(ruido_blanco(m, RNG), 180) * golpe(m, 0.03, 0.004) * 0.35

    x = thump(0.0, 68, 1.0)
    if doble:
        k = int(0.19 * SR); x[k:] += 0.6 * thump(0.19, 58, 1.0)[:n - k]
    return norm(x) * vel


def boom(vel=1.0):
    n = int(2.2 * SR); t = np.arange(n) / SR
    x = seno(31 + 45 * np.exp(-t / 0.12), t) * golpe(n, 0.75, 0.004)
    x += pasa_bajos(ruido_blanco(n, RNG), 160) * golpe(n, 0.08, 0.003) * 0.5
    return norm(x) * vel


def gong(vel=1.0, f=55.0):
    n = int(5.0 * SR); t = np.arange(n) / SR
    x = np.zeros(n)
    for r, a, d in zip((1.0, 1.48, 2.19, 2.93, 3.76, 4.83, 6.1), (1, .6, .45, .3, .2, .12, .07), (3.0, 2.4, 1.9, 1.4, 1.0, .7, .5)):
        x += a * np.sin(2 * np.pi * f * r * t + RNG.uniform(0, 6.28)) * np.exp(-t / d)
    x += pasa_bajos(ruido_blanco(n, RNG), 4500) * golpe(n, 0.6, 0.01) * 0.35
    return norm(pasa_bajos(x, 7000)) * vel * 0.6


def campana_inharmonica(f, dur=6.0, vel=1.0, dec=3.0):
    """La campana inharmónica de la Forja (índice 1,41: la firma del vacío).
    v6.190: paso bajo a 6.000 Hz — los parciales de 6,5 kHz+ de la v6.189
    eran energía pura > 5 kHz (anti-chillido)."""
    n = int(dur * SR); t = np.arange(n) / SR
    x = campana(f, t, inarmonico=1.41, decaimiento=dec)
    x = pasa_bajos(x, 6000) * ventana(n, 0, dur, 0.002)
    return norm(x) * vel


def riser(dur, vel=1.0, f0=200.0, f1=TOPE_SWEEP):
    n = int(dur * SR); u = np.arange(n) / n
    f1 = min(f1, TOPE_SWEEP)
    x = filtro_variable(ruido_blanco(n, RNG), "band", f0 * (f1 / f0) ** u, orden=2, octavas=1.0)
    return norm(x * u ** 2.2 * ventana(n, 0, dur, 0.02)) * vel


def grito(dur, f0=150.0, f1=2400.0, vel=1.0, semilla=0):
    """EL GRITO DEL VACÍO — v6.190: TECHO de barrido 3.200 Hz (la v6.189
    gritaba hasta 8.000: EL chillido de mitad de pista)."""
    n = int(dur * SR); u = np.arange(n) / n
    g = np.random.default_rng(semilla)
    f1 = min(f1, TOPE_SWEEP)
    fc = f0 * (f1 / f0) ** (u ** 0.8)
    ruido = ruido_blanco(n, g)
    y = filtro_variable(ruido, "band", fc, orden=2, octavas=0.5)
    y = filtro_variable(y, "band", fc, orden=2, octavas=0.22)
    trem = 0.75 + 0.25 * np.sin(2 * np.pi * (8 + 6 * u) * np.arange(n) / SR)
    return norm(y * (0.15 + 0.85 * u ** 1.6) * trem * ventana(n, 0, dur, 0.05)) * vel


def metal(f, dur, vel=1.0, brillo=1.0, corte=2600.0):
    """METAL GRAVE: sierras apiladas desafinadas + octava baja, paso bajo que se abre."""
    n = int(dur * SR); t = np.arange(n) / SR
    vib = 1 + 0.0035 * np.sin(2 * np.pi * 5.2 * t) * np.clip((t - 0.35) / 0.3, 0, 1)
    x = sum(sierra(f * d * vib, t, RNG.uniform(0, 1)) for d in (-0.004, -0.0015, 0.0015, 0.004)) / 4.0
    x = x + 0.35 * sierra(f * 0.5 * vib, t, RNG.uniform(0, 1)) + 0.25 * cuadrada(f * vib, t, RNG.uniform(0, 1))
    env = adsr(n, 0.045, 0.12, 0.82, min(0.14, dur * 0.25))
    x = filtro_variable(tanh(x, 1.6), "low", 350 + corte * brillo * env ** 1.3, orden=2)
    return norm(x * env, "rms") * vel


def cuerda(f, dur, vel=1.0, brillo=0.35):
    """CUERDA v6.190: brillo de FÁBRICA 0,35 (la v6.189 traía 0,8: el
    ostinato en semicorcheas brillaba por encima de la mezcla)."""
    n = int(dur * SR); t = np.arange(n) / SR
    x = sierra(f * 0.9975, t, RNG.uniform(0, 1)) + sierra(f * 1.0025, t, RNG.uniform(0, 1)) + 0.5 * triangulo(f, t)
    x = pasa_bajos(x, 1300 + 1500 * brillo, 2, bidireccional=True)
    return norm(x * adsr(n, 0.004, 0.05, 0.55, min(0.03, dur * 0.3))) * vel


def voz_cluster(f, dur, vel=1.0, semilla=0, arco=0.18):
    """Micropolifonía: sierra con vibrato lento propio + ruido de arco + hinchazón lenta.
    v6.190: paso bajo 4.200 (era 5.200)."""
    g = np.random.default_rng(semilla)
    n = int(dur * SR); t = np.arange(n) / SR
    vib = 1 + g.uniform(0.004, 0.011) * np.sin(2 * np.pi * g.uniform(3.0, 5.5) * t + g.uniform(0, 6.28)) * np.clip(t / 0.8, 0, 1)
    x = sierra(f * vib, t, g.uniform(0, 1)) + 0.5 * sierra(f * 2.003 * vib, t, g.uniform(0, 1))
    x = x / 1.5 + arco * pasa_banda(ruido_blanco(n, g), 1500, 4200)
    x = pasa_bajos(x, 4200)
    amp = 0.55 + 0.45 * np.sin(2 * np.pi * g.uniform(0.25, 0.7) * t + g.uniform(0, 6.28))
    return norm(x * amp * adsr(n, 0.6, 0.4, 1.0, 0.8), "rms") * vel


def coro(notas, dur, vel=1.0, semilla=0, ataque=0.22, saturar=1.3, f1=800.0, f2=1150.0, f3=2900.0):
    """CORO «AH»: sierras desafinadas + formantes (F1/F2 se mueven)."""
    g = np.random.default_rng(semilla)
    n = int(dur * SR); t = np.arange(n) / SR
    x = np.zeros(n)
    for f in notas:
        for v in range(4):
            det = 1 + (v - 1.5) * 0.0035
            vib = 1 + 0.004 * np.sin(2 * np.pi * g.uniform(4.2, 5.0) * t + g.uniform(0, 6.28)) * np.clip(t / 0.5, 0, 1)
            x += sierra(f * det * vib, t, g.uniform(0, 1))
    x /= (len(notas) * 4)
    F1 = f1 * (1 + 0.16 * np.sin(2 * np.pi * 0.9 * t))
    F2 = f2 * (1 + 0.12 * np.sin(2 * np.pi * 0.7 * t + 1.0))
    y = pasa_bajos(x, 900, 2, True) * 0.6 + 3.0 * filtro_variable(x, "band", F1, orden=2, octavas=0.45) \
        + 2.0 * filtro_variable(x, "band", F2, orden=2, octavas=0.35) + 1.0 * filtro_variable(x, "band", np.full(n, f3), orden=2, octavas=0.35)
    y = tanh(y, saturar)
    return norm(y * adsr(n, ataque, 0.2, 0.85, min(0.35, dur * 0.3)), "rms") * vel


def organo(f, dur, vel=1.0):
    """EL ÓRGANO DEL SELLO: quintas y octavas de seno + una sierra tenue,
    todo bajo 3 kHz — el cuerpo litúrgico del sujeto épico."""
    n = int(dur * SR); t = np.arange(n) / SR
    x = (seno(f, t) + 0.6 * seno(f * 2, t) + 0.35 * seno(f * 3, t)
         + 0.45 * seno(f * 1.5, t) + 0.25 * seno(f * 4, t) + 0.2 * sierra(f, t, RNG.uniform(0, 1)))
    x = pasa_bajos(x, 2800, 2, bidireccional=True)
    trem = 0.9 + 0.1 * np.sin(2 * np.pi * RNG.uniform(4.6, 5.2) * t)
    return norm(x * trem * adsr(n, 0.05, 0.15, 0.85, min(0.2, dur * 0.3)), "rms") * vel


def bajo(f, dur, vel=1.0):
    n = int(dur * SR); t = np.arange(n) / SR
    cuerpo = pasa_bajos(0.6 * sierra(f, t, RNG.uniform(0, 1)) + 0.5 * triangulo(f * 2, t), 420, 2, True)
    return norm(seno(f, t) * 0.9 + cuerpo * 0.5) * adsr(n, 0.006, 0.08, 0.75, min(0.05, dur * 0.3)) * vel


# ── ARMONÍA ───────────────────────────────────────────────────────────────
ACORDES = dict(Dm=([50, 53, 57], 38), Bb=([46, 50, 53], 34), F=([53, 57, 60], 29), C=([48, 52, 55], 36),
               Gm=([43, 46, 50], 31), A=([45, 49, 52], 33), Eb=([51, 55, 58], 39))
PROG = ["Dm", "Bb", "F", "C", "Dm", "Bb", "Gm", "A"]
TEMA = [  # el TEMA HEROICO (beat, dur_beats, MIDI) — 8 compases + la cadencia
    [(0, 1, 62), (1, 1, 69), (2, 2, 74)], [(0, 1.5, 77), (1.5, .5, 74), (2, 2, 70)],
    [(0, 1, 72), (1, 1, 74), (2, 2, 77)], [(0, 2, 76), (2, 1, 72), (3, 1, 69)],
    [(0, 1, 74), (1, 1, 75), (2, 1, 74), (3, 1, 69)], [(0, 2, 70), (2, 1, 74), (3, 1, 77)],
    [(0, 2, 79), (2, 1, 77), (3, 1, 74)], [(0, 1.5, 76), (1.5, .5, 73), (2, 2, 69)],
    # la cadencia del clímax: A | Dm (tónica larga)
    [(0, 1, 76), (1, 1, 73), (2, 2, 69)], [(0, 4, 74)]]
OST = [0, 0, 12, 0, 7, 0, 12, 0, 0, 0, 12, 0, 7, 12, 7, 0]
ACC = [1, .5, .8, .5, .9, .5, .8, .5, 1, .5, .8, .5, .9, .8, .9, .5]
TAIKO_A = [(0, 1.0), (1.5, .75), (2, .9), (3, .6), (3.5, .8)]
TAIKO_B = TAIKO_A + [(0.75, .5), (1.0, .6), (2.5, .6), (3.75, .5)]


def redoble(barra, beat0, beat1, paso_beats, vel0, vel1):
    k, b = 0, beat0
    while b < beat1 - 1e-9:
        P.poner("bat", caja(1.0), tb(barra, b), 0.05 if k % 2 else -0.05, vel0 + (vel1 - vel0) * k / max(1, (beat1 - beat0) / paso_beats - 1))
        b += paso_beats; k += 1


def compas_de_guerra(barra, acorde, denso=False, bombo4=False, meta_gong=False):
    raiz = ACORDES[acorde][1]
    for bt, v in (TAIKO_B if denso else TAIKO_A):
        P.poner("bat", taiko(v, 62), tb(barra, bt), -0.12 if bt % 1 == 0 else 0.12)
    P.poner("bat", timbal(nf(raiz), .7), tb(barra, 0), 0.0)
    P.poner("bat", timbal(nf(raiz + 7), .4), tb(barra, 2), 0.0)
    for bt in range(4):
        if bombo4 or bt in (0, 2):
            P.poner("bat", bombo(1.0 if bt % 2 == 0 else .85), tb(barra, bt))
    if meta_gong:
        P.poner("bat", gong(.6), tb(barra, 0), 0.1)


# ═══════════════════ INTRO OMINOSA (0–12,5 s) ══════════════════════════════
def intro():
    t = np.arange(N) / SR
    # EL DRON SUB: D1 (36,7 Hz) senos puros que respiran
    f0 = 36.708
    w = 2 * np.pi * t
    d = (np.sin(w * f0) + 0.5 * np.sin(w * f0 * 1.5 + 1.0) + 0.35 * np.sin(w * f0 * 2 + 2.0)
         + 0.35 * np.sin(w * f0 * 2.003 + 0.3) + 0.12 * np.sin(w * f0 * 2.122 + 0.5))
    resp = 0.72 + 0.28 * np.sin(2 * np.pi * t / 23.0 + 1.3)
    nivel = env_tramos([(0, .35), (8, .5), (12.5, .55), (20, .4), (32.5, .3), (60, .35), (80, .5), (90, .4)])
    dron = d * resp * nivel
    P.capa("bajo", np.stack([dron, dron], 1) * 0.16)
    # LAS CUERDAS GRAVES DISONANTES: D2 + Eb2 (2ª menor) + Ab2 (tritono), lento
    for v, m in enumerate((38, 39, 43, 50)):
        st = voz_cluster(nf(m), 13.0, 0.5, semilla=v)
        ang = (v + 1) * 0.7
        P.poner("cuer", st * np.cos(ang), 0.0, gan=0.24)
        P.poner("cuer", st * np.sin(ang), 0.0, gan=0.24)
    # EL LATIDO: 1,2 s → 96 BPM; el corazón se hace tambor al final
    golpes, t0 = [], 0.25
    while t0 < 8.0:
        bpm = 50 + 46 * min(1.0, (t0 - 0.25) / 7.75)
        golpes.append(t0); t0 += 60.0 / bpm
    golpes += [8.25 + 0.625 * k for k in range(4)] + [10.75 + 0.3125 * k for k in range(6)]
    for g in golpes:
        if g >= 10.75:
            k = (g - 10.75) / 1.875
            P.poner("bat", taiko(.35 + .45 * k, 58), g, 0.0)
            P.poner("bajo", latido(.55 * (1 - .6 * k), doble=False), g)
        else:
            P.poner("bajo", latido(.85 + 0.3 * min(1, g / 8)), g, -0.04)
    # LA CAMPANA INHARMÓNICA (la firma del vacío) y el riser del final
    P.poner("fx", campana_inharmonica(nf(62), 6.0, .45), 1.4, 0.35, envio=1.2)
    P.poner("fx", campana_inharmonica(nf(62), 6.0, .3), 6.9, -0.35, envio=1.2)
    P.poner("fx", riser(2.5, .3, 160, 1400), 10.0, 0.0)


# ═══════════════════ SUJETO ÉPICO (12,5–32,5 s) ═══════════════════════════
def sujeto_epico():
    P.poner("bat", boom(.6), tb(5), 0.0)
    P.poner("fx", grito(2.0, 150, 1600, .35, 7), tb(5), 0.0)   # el grito que SALUDA al tema, tenue
    for b in range(8):
        barra = 5 + b
        acorde = PROG[b]
        notas, raiz = ACORDES[acorde]
        # EL TEMA HEROICO: metales (3 octavas) + EL ÓRGANO DEL SELLO
        for (bt, db, m) in TEMA[b]:
            f, dur = nf(m), db * BEAT * 1.02
            P.poner("meta", metal(f * 0.5, dur, 1.0, brillo=0.85, corte=1500), tb(barra, bt), -0.18)
            P.poner("meta", metal(f, dur, 1.0, brillo=0.75), tb(barra, bt), 0.0)
            if m >= 74:
                P.poner("meta", metal(f * 2, dur, .5, brillo=.6, corte=2200), tb(barra, bt), 0.22)
            P.poner("meta", organo(f * 0.25, dur, .55), tb(barra, bt), 0.0)
        # EL OSTINATO OSCURO de cuerdas en semicorcheas (brillo 0,35)
        for s in range(16):
            f = nf(raiz + 24 + OST[s])
            t0 = tb(barra, s / 4)
            P.poner("cuer", cuerda(f, 0.55 * BEAT / 4, ACC[s]), t0, -0.3 if s % 2 else 0.3)
            P.poner("cuer", cuerda(f * 1.003, 0.55 * BEAT / 4, ACC[s] * .7), t0, 0.3 if s % 2 else -0.3)
        # EL BAJO en corcheas
        for e in range(8):
            off = [0, 0, 0, 12, 0, 0, 7, 0][e]
            P.poner("bajo", bajo(nf(raiz + off), 0.6 * BEAT / 2, [.9, .6, .8, .7][e % 4]), tb(barra, e / 2))
        compas_de_guerra(barra, acorde, denso=(b >= 4), bombo4=(b >= 4), meta_gong=(b == 0 or b == 4))
        if b >= 2:
            P.poner("bat", caja(1.0), tb(barra, 1), -0.12); P.poner("bat", caja(.95), tb(barra, 3), 0.12)
        if b in (3, 7):
            redoble(barra, 3, 4, .125, .3, .8)
        # EL CORO en quintas abiertas
        if b >= 4:
            r = notas[0] + 12
            P.poner("coro", coro([nf(r), nf(r + 7), nf(r + 12)], BAR * 0.98, .5, semilla=b), tb(barra), -0.3)
            P.poner("coro", coro([nf(r), nf(r + 7), nf(r + 12)], BAR * 0.98, .5, semilla=b + 50), tb(barra), 0.3)


# ═══════════════════ DESARROLLO OSCURO (32,5–60 s · brillo 0,10) ═══════════
CLUSTERS = [(0, 4, [62, 63, 64, 65, 66, 67, 70, 71], .5), (4, 8, [64, 65, 66, 67, 68, 69, 72, 73], .65),
            (8, 12, [63, 64, 65, 66, 67, 68, 69, 70, 71, 75], .8), (12, 16, [63, 64, 65, 66, 67, 68, 69, 70, 71, 75], .95)]


def desarrollo_oscuro():
    g = np.random.default_rng(77)
    # 1) el pad grave: el bajo largo camina al TRITONO (D2 → Ab1)
    for (b0, b1, voces, vel) in CLUSTERS:
        raiz = 38 if (b0 // 4) % 2 == 0 else 32
        for k in range(b1 - b0):
            P.poner("bajo", bajo(nf(raiz), BAR * 1.05, .85), tb(13 + b0 + k))
        for v, m in enumerate(voces):
            pan = -0.8 + 1.6 * v / (len(voces) - 1)
            P.poner("cuer", voz_cluster(nf(m), (b1 - b0) * BAR + 0.8, vel, semilla=200 + b0 * 10 + v), tb(13 + b0) - 0.4, pan)
    # 2) EL CORO LEJANO: el «AH» del vacío, pianissimo, todo bajo 3 kHz
    for k in range(4):
        t0 = 34 + k * 6.0
        base = [50 + k % 2, 57 + k % 2, 63 + (k % 3)]
        for pan in (-0.45, 0.45):
            P.poner("coro", coro([nf(m) for m in base], 5.5, .30, semilla=400 + k * 9 + (pan > 0),
                                 ataque=1.2, saturar=1.0, f1=620, f2=950, f3=2100), t0, pan, envio=1.4)
    # 3) los PULSOS IRREGULARES 7:5:3 — 8 compases (128 semicorcheas) = 105 unidades
    u = 128.0 / 105.0
    for k in range(10):
        P.poner("bat", taiko(.5 + .3 * np.sin(k * 1.3), 50), tb(17) + (k * 7 * u) * BEAT / 4, -0.4)
        if k % 4 == 0:
            P.poner("bat", boom(.3), tb(17) + (k * 7 * u) * BEAT / 4)
    for k in range(14):
        P.poner("bat", taiko(.4 + .25 * np.cos(k * 0.9), 68), tb(17) + (k * 5 * u) * BEAT / 4, 0.0)
    for k in range(23):
        P.poner("bat", taiko(.28 + .25 * np.sin(k * 0.7), 84), tb(17) + (k * 3 * u) * BEAT / 4, 0.4)
    # 4) campanas inharmónicas dispersas (bajo 6 kHz)
    for (b, bt, m, v) in [(0, 0, 74, .4), (3, 2, 80, .45), (5, 0, 68, .4), (8, 1, 69, .4), (11, 0, 86, .5), (13, 2, 68, .45)]:
        P.poner("fx", campana_inharmonica(nf(m), 7.0, v), tb(13 + b, bt), 0.3 if b % 2 else -0.3, envio=1.2)
    # 5) EL GRITO DEL VACÍO, tenue y tapado (2400 Hz máx, y el brillo 0,10 lo hunde)
    P.poner("fx", grito(2 * BAR, 200, 2400, .30, 1), tb(15), -0.3)
    P.poner("fx", grito(2 * BAR, 200, 2400, .30, 2), tb(15), 0.3)
    P.poner("fx", grito(4 * BAR, 150, 2000, .4, 3), tb(19), -0.35)
    P.poner("fx", grito(4 * BAR, 150, 2000, .4, 4), tb(19), 0.35)
    P.poner("fx", gong(.4, 48), tb(19))
    # 6) el riser hacia el clímax (barrido contenido, sin chillar)
    P.poner("fx", riser(2 * BAR, .5, 120, TOPE_SWEEP), tb(21), 0.0)


# ═══════════════════ CLÍMAX ÉPICO (60–80 s) ═══════════════════════════════
def climax_epico():
    P.poner("bat", boom(1.0), tb(24))
    for b in range(8):
        barra = 24 + b
        acorde = PROG[b] if b < 6 else ["A", "Dm"][b - 6]
        notas, raiz = ACORDES[acorde]
        for (bt, db, m) in TEMA[b]:
            f, dur = nf(m), db * BEAT * 1.02
            P.poner("meta", metal(f * 0.5, dur, 1.0, 1.15, 1800), tb(barra, bt), -0.18)
            P.poner("meta", metal(f, dur, 1.0, 1.0, 2400), tb(barra, bt))
            P.poner("meta", metal(f * 2, dur, .55, .85, 2800), tb(barra, bt), 0.22)
            P.poner("meta", organo(f * 0.25, dur, .6), tb(barra, bt), 0.0)
            if b >= 6:   # LA RESOLUCIÓN: las cuerdas doblan al unísono
                P.poner("cuer", cuerda(f * 2, 2 * BAR, .8, 0.6), tb(barra, bt), -0.4)
                P.poner("cuer", cuerda(f * 2, 2 * BAR, .8, 0.6), tb(barra, bt), 0.4)
        if b < 6:
            for s in range(16):
                f = nf(raiz + 24 + OST[s])
                P.poner("cuer", cuerda(f, 0.55 * BEAT / 4, ACC[s] * 1.1), tb(barra, s / 4), -0.3 if s % 2 else 0.3)
                P.poner("cuer", cuerda(f * 1.003, 0.55 * BEAT / 4, ACC[s] * .8), tb(barra, s / 4), 0.3 if s % 2 else -0.3)
            for e in range(8):
                P.poner("bat", bombo(1.0 if e % 2 == 0 else .8), tb(barra, e / 2))
                P.poner("bajo", bajo(nf(raiz + [0, 0, 0, 12, 0, 0, 7, 0][e]), 0.6 * BEAT / 2, [.9, .6, .8, .7][e % 4]), tb(barra, e / 2))
            compas_de_guerra(barra, acorde, denso=True, bombo4=False, meta_gong=(b % 3 == 0))
            P.poner("bat", caja(1.0), tb(barra, 1), -0.12); P.poner("bat", caja(.95), tb(barra, 3), 0.12)
            if b in (2, 5):
                redoble(barra, 3, 4, .125, .35, .9)
            # EL CORO fortissimo: disonante (raiz, +1, tritono, 7ªM) → la TÓNICA
            r = notas[0]
            dis = [nf(r), nf(r + 1), nf(r + 6), nf(r + 11), nf(r + 13)]
            ton = [nf(50), nf(57), nf(62), nf(69)]
            for pan in (-0.45, 0.45):
                P.poner("coro", coro(dis, 3 * BEAT, .9, semilla=b * 2 + (pan > 0), ataque=0.07, saturar=2.0), tb(barra), pan)
                P.poner("coro", coro(ton, BEAT * 1.6, .9, semilla=b * 2 + 7 + (pan > 0), ataque=0.05, saturar=1.8), tb(barra, 3), pan)
            for v, m in enumerate([62, 63, 64, 65, 66, 68, 69, 70]):
                P.poner("cuer", voz_cluster(nf(m), BAR + 0.6, .38, semilla=300 + v + 10 * (b % 4), arco=0.08), tb(barra), -0.8 + 1.6 * v / 7)
        else:         # b = 6, 7: LA CADENCIA — gong, timbal, tónica larga
            for pan in (-0.4, 0.4):
                P.poner("coro", coro([nf(50), nf(53), nf(57), nf(62), nf(69)], 2.5 * BAR, .9, semilla=900 + b + (pan > 0), ataque=0.08, saturar=1.8), tb(barra), pan)
            if b == 6:
                P.poner("bat", gong(1.0, 55), tb(barra)); P.poner("bat", boom(1.0), tb(barra))
                P.poner("bat", timbal(nf(38), 1.0), tb(barra)); P.poner("bat", taiko(1.0, 58), tb(barra))
                P.poner("fx", campana_inharmonica(nf(62), 7.0, .6), tb(barra), 0.0, envio=1.2)
                P.poner("bajo", bajo(nf(38), BAR, 1.0), tb(barra))
    P.poner("fx", grito(2 * BAR, 300, 2600, .45, 5), tb(29), -0.3)
    P.poner("fx", grito(2 * BAR, 300, 2600, .45, 6), tb(29), 0.3)


# ═══════════════════ FINAL: EL VACÍO (80–90 s) ════════════════════════════
def final_vacio():
    # LA CAÍDA AL VACÍO: sub 55→28 Hz en 8 s (el grimorio se cierra)
    n = int(9.0 * SR)
    t = np.arange(n) / SR
    fsub = 55.0 * (28.0 / 55.0) ** (t / 9.0)
    sub = seno(fsub, t) * (golpe(n, 6.5, 0.8) * (0.4 + 0.6 * np.minimum(t / 1.2, 1.0)))
    sub += 0.35 * seno(fsub * 0.5, t) * golpe(n, 7.0, 0.8)
    P.poner("bajo", norm(sub) * 0.55, 80.2, 0.0, envio=0.25)
    # el eco de la campana del intro, una octava arriba, muriendo
    P.poner("fx", campana_inharmonica(nf(74), 8.0, .35), 80.4, 0.3, envio=1.5)
    P.poner("fx", campana_inharmonica(nf(62), 7.0, .22), 83.2, -0.3, envio=1.5)
    # el coro se apaga sobre la tónica abierta
    for pan in (-0.35, 0.35):
        P.poner("coro", coro([nf(50), nf(57), nf(62)], 3 * BAR, .4, semilla=950 + (pan > 0), ataque=0.5, saturar=1.0, f1=600, f2=900, f3=2000), 80.0, pan, envio=1.3)
    # el corazón: dos golpes que se apagan
    P.poner("bajo", latido(.6), 80.6, -0.04)
    P.poner("bajo", latido(.4, doble=False), 83.4, 0.04)
    # los últimos taiko, cada vez más lejos
    P.poner("bat", taiko(.5, 56), tb(32, 2), 0.0)
    P.poner("bat", taiko(.3, 52), tb(33, 2), 0.0)


# ═══════════════════ LOS LECHOS: SUSURROS + BRUMA (continuos) ══════════════
def lechos():
    t = np.arange(N) / SR
    # LOS SUSURROS: ruido 1/f pasa-banda 350–2.600 Hz (la v6.189 subía a 4.200:
    # energía sostenida > 5 kHz NO, pero sumada al resto empujaba la ventana)
    rng = np.random.default_rng(31)
    nivel_sus = env_tramos([(0, .5), (12, .55), (30, .6), (33, .8), (55, .7), (60, .55), (78, .6), (82, .4), (90, .3)], 1.2)
    silab = np.zeros(N)
    tt = 0.0
    while tt < DUR:
        a, wd = rng.uniform(0.2, 1.0), rng.uniform(0.03, 0.09)
        m = int(5 * wd * SR)
        bulto = a * np.exp(-0.5 * (np.arange(m) / SR / (wd / 2.5)) ** 2)
        i0 = int(tt * SR)
        i1 = min(N, i0 + m)
        if i1 > i0:
            silab[i0:i1] += bulto[:i1 - i0]
        tt += rng.uniform(0.10, 0.32)
    silab = silab / (silab.max() + 1e-12)
    sus = np.zeros((N, 2))
    for ch, semi in ((0, 11), (1, 12)):
        rng_ch = np.random.default_rng(semi)
        fr = np.maximum(np.fft.rfftfreq(N, 1.0 / SR), 1.0)
        Xch = (rng_ch.standard_normal(len(fr)) + 1j * rng_ch.standard_normal(len(fr))) * fr ** -0.6
        Xch[0] = 0
        rch = np.fft.irfft(Xch, n=N)
        s = pasa_banda(rch, 350, 2600, 2, bidireccional=True)
        sus[:, ch] = norm(s, "rms") * (0.3 + 0.7 * silab) * nivel_sus
    P.capa("fx", sus * 0.05, envio=0.9)
    # LA BRUMA: ruido pardo paso bajo 240 Hz — la respiración del vacío
    bruma = np.zeros((N, 2))
    resp = 0.5 + 0.5 * np.sin(2 * np.pi * t / 11.0) * np.sin(2 * np.pi * t / 7.0 + 0.7)
    niv = env_tramos([(0, .8), (12, .6), (33, .9), (60, 1.0), (80, 1.1), (90, .9)], 1.5)
    for ch, semi in ((0, 21), (1, 22)):
        rg = np.random.default_rng(semi)
        rb = np.cumsum(rg.standard_normal(N))
        rb -= np.linspace(rb[0], rb[-1], N)
        bruma[:, ch] = norm(pasa_bajos(rb, 240, 4), "rms") * resp * niv
    P.capa("fx", bruma * 0.035, envio=0.6)


# ═══════════════════ EL MASTER ════════════════════════════════════════════
def reverb_envio(envio, t60=2.6, cola=3.5, nivel=0.42):
    mono = envio.mean(axis=1)
    out = np.zeros((N, 2))
    M = N + int(cola * SR) + 1          # la longitud COMÚN de la convolución lineal
    X = np.fft.rfft(mono, M)            # (mono rellenado con ceros hasta M)
    for ch, semi in ((0, 61), (1, 62)):
        ir = impulso_sala(cola, t60, 0.03, 4200, 5, rng=np.random.default_rng(semi))
        hum = np.fft.irfft(X * np.fft.rfft(ir, M), n=M)[:N]
        out[:, ch] = hum * (_rms(mono) / _rms(hum)) * nivel
    return out


def true_peak_4x(x, bloque=1 << 21, solape=1 << 14):
    peor = 0.0
    n = x.shape[0]
    for ch in range(x.shape[1]):
        for i0 in range(0, n, bloque):
            i1 = min(n, i0 + bloque)
            a, b = max(0, i0 - solape), min(n, i1 + solape)
            seg = np.ascontiguousarray(x[a:b, ch], dtype=np.float64)
            m = len(seg)
            Y = np.zeros(2 * m + 1, dtype=complex)
            Y[:m // 2 + 1] = np.fft.rfft(seg)
            y = np.fft.irfft(Y, n=4 * m)
            del Y
            peor = max(peor, float(np.abs(y[4 * (i0 - a): 4 * (i1 - a)]).max()) * 4.0)
            del y
    return peor


def db(v):
    return 20 * math.log10(max(float(v), 1e-12))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--q", default="8")
    a = ap.parse_args()
    print(f"«AETHON SELLADO» v6.190 · {BPM} BPM · {N_BARS} compases · {DUR:.3f} s · {N} muestras")
    for nombre, fn in (("intro", intro), ("sujeto épico", sujeto_epico), ("desarrollo oscuro", desarrollo_oscuro),
                       ("clímax", climax_epico), ("final vacío", final_vacio), ("lechos", lechos)):
        tini = time.time()
        fn()
        print(f"  {nombre:18s} sintetizado en {time.time() - tini:6.1f} s", flush=True)
    GAN = dict(bat=1.0, bajo=0.9, meta=0.75, cuer=0.55, coro=0.6, fx=1.0)
    envio = P.b.pop("envio").astype(np.float64)

    # ── EL MOTOR v6.190: BRILLO ESPECTRAL POR SECCIÓN sobre los bancos agudos ──
    # Los bancos de armónicos agudos (meta + cuer) se procesan ANTES de mezclar:
    # la curva de brillo de las 5 secciones escala sus parciales > 4,2 kHz.
    bancos = [P.b["meta"].astype(np.float64) * GAN["meta"],
              P.b["cuer"].astype(np.float64) * GAN["cuer"]]
    meta_brillo = aplicar_brillo([P.b["meta"].astype(np.float64)], SECCIONES,
                                 brillo_max_db=+3.0, brillo_min_db=-10.0) * GAN["meta"]
    cuer_brillo = aplicar_brillo([P.b["cuer"].astype(np.float64)], SECCIONES,
                                 brillo_max_db=+2.0, brillo_min_db=-10.0) * GAN["cuer"]
    P.b.pop("meta"); P.b.pop("cuer")
    del bancos

    mix = np.zeros((N, 2))
    mix += meta_brillo + cuer_brillo
    mix += P.b.pop("bat").astype(np.float64) * GAN["bat"]
    mix += P.b.pop("bajo").astype(np.float64) * GAN["bajo"]
    mix += P.b.pop("coro").astype(np.float64) * GAN["coro"]
    mix += P.b.pop("fx").astype(np.float64) * GAN["fx"]
    del P.b

    print("  la sala (convolución)…")
    mix += reverb_envio(envio)
    del envio

    # ── EL MOTOR v6.190: CURVA DE DINÁMICA (nodos t,dB, PCHIP monótona) ──
    mix *= curva_dinamica(N, DINAMICA)[:, None]
    print("  curva de dinámica aplicada: %d nodos" % len(DINAMICA))

    # limpieza: HP 24 Hz + suaviza 17,5–19 kHz (fase cero, sin borde)
    f = np.fft.rfftfreq(N, 1.0 / SR)
    with np.errstate(divide="ignore"):
        hp = np.where(f > 0, 1 / np.sqrt(1 + (24.0 / np.maximum(f, 1e-6)) ** 6), 0.0)
    lp = np.where(f <= 16500, 1.0, np.where(f >= 18500, 0.0, 0.5 + 0.5 * np.cos(np.pi * (f - 16500) / 2000)))
    for ch in (0, 1):
        X = np.fft.rfft(mix[:, ch])
        mix[:, ch] = np.fft.irfft(X * hp * lp, n=N)

    # el pegamento y el limitador
    mix /= np.abs(mix).max()
    mix = np.tanh(mix * 1.35) / 1.35
    mix *= 0.90 / float(np.abs(mix).max())
    # los fundidos de borde: arranque 12 ms, caída final 0,5 s (la caída al vacío)
    fi, fo = int(0.012 * SR), int(0.5 * SR)
    mix[:fi] *= np.linspace(0, 1, fi)[:, None]
    mix[-fo:] *= (np.linspace(1, 0, fo) ** 1.5)[:, None]

    # ── EL MOTOR v6.190: ANTI-CHILLIDO sobre la mezcla final ──
    peor, tpeor, ventanas = picos_agudos_db(mix)
    print(f"  anti-chillido (crudo): peor ventana {peor:+.2f} dB en t={tpeor:.1f} s [umbral −18 dB]")
    if peor >= -18.0:
        print("  ¡AVISO! el crudo chilla — revisar los bancos")
    informe = {"pista": "AethonSellado", "version": "v6.190", "bpm": BPM, "tonalidad": "Re frigio/menor",
               "muestras": N, "duracion_s": round(DUR, 3), "buses": {},
               "dinamica_nodos_db": DINAMICA, "brillo_efectivo": curva_brillo_valores(SECCIONES, DUR)}

    # EL TECHO: pico verdadero (4×) del WAV a −1,3 dBFS; el OGG se verifica y se corrige
    objetivo = 10 ** (-1.3 / 20)
    wav = "/home/z/my-project/download/Musica_AethonSellado_v6.190.wav"
    os.makedirs(os.path.dirname(wav), exist_ok=True)
    import soundfile as sf
    ogg = os.path.join(RAIZ, "AethonMod/Music/AethonSellado.ogg")
    for intento in range(4):
        mix *= objetivo / true_peak_4x(mix)
        sf.write(wav, _pcm16(mix), SR, subtype="PCM_16")
        subprocess.run(["ffmpeg", "-y", "-v", "error", "-i", wav, "-c:a", "libvorbis", "-q:a", a.q, ogg], check=True)
        raw = subprocess.run(["ffmpeg", "-v", "error", "-i", ogg, "-f", "f32le", "-acodec", "pcm_f32le", "-"], check=True, capture_output=True).stdout
        dec = np.frombuffer(raw, dtype=np.float32).reshape(-1, 2).astype(np.float64)
        tp = true_peak_4x(dec)
        print(f"  intento {intento}: OGG {len(dec)} muestras · true peak {db(tp):+.2f} dBFS · {os.path.getsize(ogg)/1e6:.2f} MB")
        # EL ANTI-CHILLIDO y el resto de medidas SOBRE EL OGG REAL
        peor_ogg, tp_ogg, ventanas_ogg = picos_agudos_db(dec)
        ok_ogg = peor_ogg < -18.0
        print(f"  anti-chillido (OGG): peor ventana {peor_ogg:+.2f} dB en t={tp_ogg:.1f} s → {'✔' if ok_ogg else '✘ CHILLA'}")
        del dec
        if db(tp) <= -1.0 and ok_ogg:
            break
        objetivo *= 10 ** ((-1.05 - db(tp)) / 20)
    informe["true_peak_ogg_dbfs"] = round(db(tp), 2)
    informe["ogg_bytes"] = os.path.getsize(ogg)
    informe["picos_agudos"] = {"peor_db": round(peor_ogg, 2), "peor_t": round(tp_ogg, 1),
                               "umbral_db": -18.0, "ventanas": [list(v) for v in ventanas_ogg]}

    # ── EL MOTOR v6.190: EXPORTAR LAS SECCIONES (el contrato con la coreografía) ──
    ruta_json = os.path.join(AQUI, "musica_aethonsellado_v6189.json")
    exportar_secciones_json(ruta_json, SECCIONES, DUR, extra=informe)
    print("  JSON de secciones:", ruta_json)
    print("LISTO —", ogg, "·", wav)
    return 0


if __name__ == "__main__":
    main()
