#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
=============================================================================
 musica_aethonsellado_v6189.py — «AETHON SELLADO», LA BANDA SONORA DEL JEFE
=============================================================================
 LA LETRA: «crear la banda sonora para el jefe Aethon Sellado … es un jefe, la
 banda sonora debe ser epica en todos los sentidos y además de tipo horror
 cosmico».

 Quién es el jefe (leído, sin tocar, en Content/NPCs/AethonSellado.cs): EL DIOS
 SELLADO — el grimorio pequeño y vivo cuyo OJO mira, la CORONA DE LOS ONCE OJOS,
 las SOMBRAS DE LA PÁGINA (1 → 10), LA IRA DE UN SER EXTERIOR (fases 2 y 3), los
 ANILLOS RÚNICOS SOLARES y EL TELETRANSPORTE EN BRUMA. Hoy suena con la música
 vanilla del Señor de la Luna (`Music = MusicID.LunarBoss;`, línea 164): esta
 pista es la suya.

 EL LOOP PERFECTO POR CONSTRUCCIÓN: TODO es una señal CIRCULAR de N muestras
 (72 compases × 2,5 s = 180,000 s exactos). Cada evento se coloca módulo N, los
 lechos continuos (dron, susurros, bruma) nacen periódicos (ruido por iFFT,
 envolventes circulares, LFO de frecuencia k/DUR), la sala se aplica por
 convolución CIRCULAR (la cola del final cae sobre el principio) y los filtros
 del master se aplican en el dominio de la frecuencia (fase cero y sin borde).
 El único no-periodicidad posible es el ruido de dither (1 LSB).

 LA TABLA DE SECCIONES (96 BPM · compás 2,5 s · 4/4 · Re frigio/menor):
   Intro        compases  0– 8   0:00.000–0:20.000   dron sub D1 + latido 1,2 s→96 BPM + susurros + campana
   Tema A       compases  8–24   0:20.000–1:00.000   ÉPICO: metales graves, tema heroico, taiko marcial, ostinato, coro
   Tema B       compases 24–40   1:00.000–1:40.000   HORROR: clusters, tritonos, pulsos 7:5:3, grito del vacío
   Clímax       compases 40–60   1:40.000–2:30.000   A+B: tema heroico sobre clusters, doble bombo, coro ff → tónica
   Cierre→loop  compases 60–72   2:30.000–3:00.000   cae al dron; susurros colando hasta el empalme

 Síntesis: LA FORJA (forja_sonido_v6189: sierras polyBLEP, filtro variable sin
 costuras, ruidos, ADSR, sala por bloques) + los patrones del motor de la casa.
 Salida: AethonMod/Music/AethonSellado.ogg + download/Musica_AethonSellado_v6.189.wav
 USO: python3 tools/musica_aethonsellado_v6189.py [--q 8]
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
                                adsr, golpe, ventana, pasa_bajos, pasa_altos, pasa_banda,
                                filtro_variable, panoramica, tanh, impulso_sala, _pcm16)

# ── LA REJILLA ────────────────────────────────────────────────────────────
BPM = 96.0
BEAT = 60.0 / BPM            # 0,625 s
BAR = 4 * BEAT               # 2,5 s
N_BARS = 72
DUR = N_BARS * BAR           # 180,000 s
N = int(round(DUR * SR))
SECCIONES = [("Intro", 0, 8), ("Tema A", 8, 24), ("Tema B", 24, 40),
             ("Clímax", 40, 60), ("Cierre→loop", 60, 72)]
RNG = np.random.default_rng(6189)


def tb(barra, beat=0.0):
    return barra * BAR + beat * BEAT


def nf(m):
    return 440.0 * 2.0 ** ((m - 69) / 12.0)


def _rms(x):
    return float(np.sqrt(np.mean(np.asarray(x) ** 2))) + 1e-12


def norm(x, modo="pico"):
    x = np.asarray(x, dtype=np.float64)
    return x / (np.abs(x).max() if modo == "pico" else _rms(x) + 1e-12)


# ── HELPERS CIRCULARES ───────────────────────────────────────────────────
def suavizar_circular(x, ancho_s):
    w = max(3, int(ancho_s * SR)) | 1
    k = np.zeros(N)
    h = np.hanning(w + 2)[1:-1]
    k[:w] = np.roll(h, -(w // 2))
    k /= k.sum()   # núcleo NORMALIZADO (ganancia unidad: la envolvente conserva su nivel)
    return np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(k, N), n=N)


def ruido_periodica(semilla, pendiente=0.5):
    """Ruido de espectala 1/f^pendiente EXACTAMENTE periódico en N."""
    g = np.random.default_rng(semilla)
    f = np.fft.rfftfreq(N, 1.0 / SR)
    X = g.standard_normal(len(f)) + 1j * g.standard_normal(len(f))
    X[0] = 0.0
    X[1:] *= f[1:] ** (-pendiente)
    return norm(np.fft.irfft(X, n=N), "rms")


HIST = 8192   # muestras de HISTORIA (el final del loop) con las que arrancan los filtros de los lechos


def fv_circular(r, F, octavas):
    """filtro_variable con HIST muestras de historia previa (el final del loop): el filtro ya está
    asentado cuando llega el seam → ninguna discontinuidad en el empalme. La cutoff viaja con la señal."""
    rp = np.concatenate([r[-HIST:], r])
    Fp = np.concatenate([F[-HIST:], F])
    return filtro_variable(rp, "band", Fp, orden=2, octavas=octavas)[HIST:]


def env_periodica(puntos, suavizado=0.6):
    """Envolvente circular por puntos de control (t, valor)."""
    ts = np.array([p[0] for p in puntos], float)
    vs = np.array([p[1] for p in puntos], float)
    e = np.interp(np.arange(N) / SR, np.concatenate([[ts[-1] - DUR], ts, [ts[0] + DUR]]),
                  np.concatenate([[vs[-1]], vs, [vs[0]]]))
    return suavizar_circular(e, suavizado) if suavizado else e


def env_silabica(semilla):
    """Ritmo de sílabas (bultos gaussianos aleatorios, envueltos en el círculo)."""
    g = np.random.default_rng(semilla)
    e = np.zeros(N)
    t = g.uniform(0.0, 0.3)
    while t < DUR:
        a, w = g.uniform(0.2, 1.0), g.uniform(0.03, 0.09)
        m = int(5 * w * SR)
        b = a * np.exp(-0.5 * (np.arange(m) / SR / (w / 2.5)) ** 2)
        i0 = int(t * SR)
        i1 = i0 + m
        if i1 <= N:
            e[i0:i1] += b
        else:
            e[i0:] += b[:N - i0]
            e[:i1 - N] += b[N - i0:]
        t += g.uniform(0.10, 0.32)
    s = e / (e.max() + 1e-12)
    return 0.25 + 0.75 * s


# ── LA PISTA (buses estéreo circulares) ──────────────────────────────────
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
        i0 = int(round(t0 * SR)) % N
        n = min(len(x), N)
        fin = i0 + n
        env = ENVIOS[bus] if envio is None else envio
        for dst, g in ((self.b[bus], 1.0), (self.b["envio"], env)):
            if g == 0.0:
                continue
            src = x[:n] * g
            if fin <= N:
                dst[i0:fin] += src
            else:
                k = N - i0
                dst[i0:] += src[:k]
                dst[:fin - N] += src[k:]

    def capa(self, bus, st, gan=1.0, envio=None):
        """Capa continua de longitud N (ya circular)."""
        env = ENVIOS[bus] if envio is None else envio
        self.b[bus] += (st * gan).astype(np.float32)
        if env:
            self.b["envio"] += (st * gan * env).astype(np.float32)


P = Pista()

# ── INSTRUMENTOS (la Forja) ──────────────────────────────────────────────
def taiko(vel=1.0, f=64.0):
    n = int(0.9 * SR); t = np.arange(n) / SR
    f0 = f * RNG.uniform(0.96, 1.04)
    fr = f0 * (1 + 0.9 * np.exp(-t / 0.022))
    x = seno(fr, t) * golpe(n, 0.33, 0.002) + 0.5 * seno(fr * 1.58, t) * golpe(n, 0.07, 0.001)
    x += pasa_bajos(pasa_banda(ruido_blanco(n, RNG), 120, 2600) * golpe(n, 0.045, 0.0005), 4000) * 0.9
    return norm(x) * vel * 0.8


def bombo(vel=1.0):
    n = int(0.45 * SR); t = np.arange(n) / SR
    x = seno(46 + 150 * np.exp(-t / 0.028), t) * golpe(n, 0.20, 0.0015)
    x += pasa_bajos(ruido_blanco(n, RNG), 3500) * golpe(n, 0.004, 0.0003) * 0.5
    return norm(x) * vel


def caja(vel=1.0, tono=185.0):
    n = int(0.28 * SR); t = np.arange(n) / SR
    r = pasa_bajos(pasa_banda(ruido_blanco(n, RNG), 350, 5200) * golpe(n, 0.075, 0.0008), 6500)
    return norm(r + 0.6 * seno(tono, t) * golpe(n, 0.035, 0.001)
                + 0.5 * pasa_banda(ruido_blanco(n, RNG), 1500, 4000) * golpe(n, 0.012)) * vel * 0.8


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
    x += pasa_bajos(ruido_blanco(n, RNG), 5000) * golpe(n, 0.6, 0.01) * 0.35
    return norm(pasa_bajos(x, 9000)) * vel * 0.6


def campana_inharmonica(f, dur=6.0, vel=1.0, dec=3.0):
    """La campana inharmónica de la Forja, índice 1,41 (la firma del vacío)."""
    n = int(dur * SR); t = np.arange(n) / SR
    x = campana(f, t, inarmonico=1.41, decaimiento=dec)
    x = pasa_bajos(x, 10000) * ventana(n, 0, dur, 0.002)
    return norm(x) * vel


def riser(dur, vel=1.0, f0=300.0, f1=8000.0):
    n = int(dur * SR); u = np.arange(n) / n
    x = filtro_variable(ruido_blanco(n, RNG), "band", f0 * (f1 / f0) ** u, orden=2, octavas=1.0)
    return norm(x * u ** 2.2 * ventana(n, 0, dur, 0.02)) * vel


def grito(dur, f0=200.0, f1=8000.0, vel=1.0, semilla=0):
    """EL GRITO DEL VACÍO: banda de ruido que barre f0→f1 con resonancia (2 etapas)."""
    n = int(dur * SR); u = np.arange(n) / n
    g = np.random.default_rng(semilla)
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


def cuerda(f, dur, vel=1.0, brillo=0.8):
    n = int(dur * SR); t = np.arange(n) / SR
    x = sierra(f * 0.9975, t, RNG.uniform(0, 1)) + sierra(f * 1.0025, t, RNG.uniform(0, 1)) + 0.5 * triangulo(f, t)
    x = pasa_bajos(x, 1800 + 1800 * brillo, 2, bidireccional=True)
    return norm(x * adsr(n, 0.004, 0.05, 0.55, min(0.03, dur * 0.3))) * vel


def voz_cluster(f, dur, vel=1.0, semilla=0, arco=0.22):
    """Micropolifonía: sierra con vibrato lento propio + ruido de arco + hinchazón lenta."""
    g = np.random.default_rng(semilla)
    n = int(dur * SR); t = np.arange(n) / SR
    vib = 1 + g.uniform(0.004, 0.011) * np.sin(2 * np.pi * g.uniform(3.0, 5.5) * t + g.uniform(0, 6.28)) * np.clip(t / 0.8, 0, 1)
    x = sierra(f * vib, t, g.uniform(0, 1)) + 0.5 * sierra(f * 2.003 * vib, t, g.uniform(0, 1))
    x = x / 1.5 + arco * pasa_banda(ruido_blanco(n, g), 1800, 7000)
    x = pasa_bajos(x, 5200)
    amp = 0.55 + 0.45 * np.sin(2 * np.pi * g.uniform(0.25, 0.7) * t + g.uniform(0, 6.28))
    return norm(x * amp * adsr(n, 0.6, 0.4, 1.0, 0.8), "rms") * vel


def coro(notas, dur, vel=1.0, semilla=0, ataque=0.22, saturar=1.3, f1=800.0, f2=1150.0, f3=2900.0):
    """CORO «AH»: sierras desafinadas + formantes (filtro variable, F1/F2 se mueven)."""
    g = np.random.default_rng(semilla)
    n = int(dur * SR); t = np.arange(n) / SR
    x = np.zeros(n)
    for f in notas:
        for v in range(4):
            det = 1 + (v - 1.5) * 0.0035
            vib = 1 + 0.004 * np.sin(2 * np.pi * g.uniform(4.2, 5.0) * t + g.uniform(0, 6.28)) * np.clip(t / 0.5, 0, 1)
            x += sierra(f * det * vib, t, g.uniform(0, 1))
    x /= (len(notas) * 4)
    u = t / max(dur, 1e-6)
    F1 = f1 * (1 + 0.16 * np.sin(2 * np.pi * 0.9 * t))
    F2 = f2 * (1 + 0.12 * np.sin(2 * np.pi * 0.7 * t + 1.0))
    y = pasa_bajos(x, 900, 2, True) * 0.6 + 3.0 * filtro_variable(x, "band", F1, orden=2, octavas=0.45) \
        + 2.0 * filtro_variable(x, "band", F2, orden=2, octavas=0.35) + 1.0 * filtro_variable(x, "band", np.full(n, f3), orden=2, octavas=0.35)
    y = tanh(y, saturar)
    return norm(y * adsr(n, ataque, 0.2, 0.85, min(0.35, dur * 0.3)), "rms") * vel


def bajo(f, dur, vel=1.0):
    n = int(dur * SR); t = np.arange(n) / SR
    cuerpo = pasa_bajos(0.6 * sierra(f, t, RNG.uniform(0, 1)) + 0.5 * triangulo(f * 2, t), 520, 2, True)
    return norm(seno(f, t) * 0.9 + cuerpo * 0.5) * adsr(n, 0.006, 0.08, 0.75, min(0.05, dur * 0.3)) * vel


# ── ARMONÍA ──────────────────────────────────────────────────────────────
ACORDES = dict(Dm=([50, 53, 57], 38), Bb=([46, 50, 53], 34), F=([53, 57, 60], 29), C=([48, 52, 55], 36),
               Gm=([43, 46, 50], 31), A=([45, 49, 52], 33), Eb=([51, 55, 58], 39))
PROG = ["Dm", "Bb", "F", "C", "Dm", "Bb", "Gm", "A", "Dm", "Eb", "Dm", "Eb", "Bb", "C", "Dm"]
TEMA = [  # el TEMA HEROICO (beat, dur_beats, MIDI) por compás — 15 compases + cadencia
    [(0, 1, 62), (1, 1, 69), (2, 2, 74)], [(0, 1.5, 77), (1.5, .5, 74), (2, 2, 70)],
    [(0, 1, 72), (1, 1, 74), (2, 2, 77)], [(0, 2, 76), (2, 1, 72), (3, 1, 69)],
    [(0, 1, 74), (1, 1, 75), (2, 1, 74), (3, 1, 69)], [(0, 2, 70), (2, 1, 74), (3, 1, 77)],
    [(0, 2, 79), (2, 1, 77), (3, 1, 74)], [(0, 1.5, 76), (1.5, .5, 73), (2, 2, 69)],
    [(0, 1, 69), (1, 1, 74), (2, 1, 77), (3, 1, 81)], [(0, 2, 82), (2, 1, 79), (3, 1, 75)],
    [(0, 1, 77), (1, 1, 76), (2, 2, 74)], [(0, 1, 75), (1, 1, 77), (2, 1, 79), (3, 1, 80)],
    [(0, 1, 82), (1, 1, 81), (2, 1, 79), (3, 1, 77)], [(0, 2, 79), (2, 1, 76), (3, 1, 72)],
    [(0, 4, 74)],
    # la cadencia del clímax (15–19): A | Bb | A (con el tritono Fa) | Dm | Dm  ← 20 compases
    [(0, 1, 76), (1, 1, 73), (2, 2, 69)], [(0, 1, 82), (1, 1, 81), (2, 2, 79)],
    [(0, 1.5, 77), (1.5, .5, 76), (2, 2, 73)], [(0, 4, 74)], [(0, 4, 74)]]
OST = [0, 0, 12, 0, 7, 0, 12, 0, 0, 0, 12, 0, 7, 12, 7, 0]
ACC = [1, .5, .8, .5, .9, .5, .8, .5, 1, .5, .8, .5, .9, .8, .9, .5]
TAIKO_A = [(0, 1.0), (1.5, .75), (2, .9), (3, .6), (3.5, .8)]
TAIKO_B = TAIKO_A + [(0.75, .5), (1.0, .6), (2.5, .6), (3.75, .5)]


def redoble(barra, beat0, beat1, paso_beats, vel0, vel1):
    k = 0
    b = beat0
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


# ═══════════════════════════ INTRO (0–20 s) ═══════════════════════════════
def intro():
    # EL DRON SUB: D1 con un número ENTERO de ciclos en el loop + parciales esnapados
    f0 = round(36.708 * DUR) / DUR
    t = np.arange(N) / SR
    snap = lambda f: round(f * DUR) / DUR
    w = 2 * np.pi * t
    d = (np.sin(w * f0) + 0.5 * np.sin(w * snap(f0 * 1.5) + 1.0) + 0.35 * np.sin(w * snap(f0 * 2) * 1.0 + 2.0)
         + 0.35 * np.sin(w * snap(f0 * 2.003) + 0.3) + 0.12 * np.sin(w * snap(f0 * 2.122) + 0.5))
    resp = 0.72 + 0.28 * np.sin(w * snap(1 / 23.0) * 0 + 2 * np.pi * round(DUR / 23.0) * t / DUR)
    nivel = env_periodica([(0, .5), (10, .62), (20, .7), (60, .7), (100, .9), (150, .75), (160, .58), (175, .5), (179.9, .5)])
    dron = d * resp * nivel
    P.capa("bajo", np.stack([dron, dron], 1) * 0.16)
    # EL LATIDO: 1,2 s → 96 BPM (50→96 lineal hasta 13,75 s), luego corcheas hasta el taiko
    golpes, t0 = [], 0.25
    while t0 < 13.5:
        bpm = 50 + 46 * min(1.0, (t0 - 0.25) / 13.5)
        golpes.append(t0); t0 += 60.0 / bpm
    golpes += [13.75 + 0.625 * k for k in range(6)] + [17.5 + 0.3125 * k for k in range(8)]
    for g in golpes:
        if g >= 17.5:   # el corazón se hace tambor
            k = (g - 17.5) / 2.1875
            P.poner("bat", taiko(.35 + .45 * k, 58), g, 0.0)
            P.poner("bajo", latido(.55 * (1 - .6 * k), doble=False), g)
        else:
            P.poner("bajo", latido(.85 + 0.35 * min(1, g / 13)), g, -0.04)
    P.poner("fx", campana_inharmonica(nf(62), 7.0, .5), tb(1, 2), 0.35, envio=1.2)   # la campana lejana
    P.poner("fx", riser(BAR, .35), tb(7), 0.0)


# ═══════════════════════════ TEMA A (20–60 s) ═════════════════════════════
def tema_a():
    for b in range(16):
        barra = 8 + b
        acorde = PROG[min(b, len(PROG) - 1)]   # b = 15 es EL QUIEBRE (sin acorde: no se usa)
        notas, raiz = ACORDES[acorde]
        if b == 15:   # EL QUIEBRE: el pulso se rompe, los clusters asoman, el redoble corre
            for k in range(16):
                P.poner("bat", taiko(.4 + .6 * k / 15, 60), tb(barra, k / 4), -0.1 + 0.2 * (k % 2))
            redoble(barra, 0, 4, .25, .25, .9)
            P.poner("fx", riser(2 * BAR, .8), tb(barra - 1), 0.0)
            for k in range(16):
                P.poner("bajo", latido(.8, doble=False), tb(barra, k / 4) + 0.0 if k % 2 == 0 else tb(barra, k / 4))
            P.poner("bajo", bajo(nf(27 + 12), BAR, .9), tb(barra, 2))    # el tritono Ab
            for v, m in enumerate(range(74, 78)):
                P.poner("cuer", voz_cluster(nf(m), BAR, .5, semilla=100 + v), tb(barra), -0.6 + 0.4 * v)
            continue
        # EL TEMA HEROICO en los metales (3 octavas: tuba + trompeta + trompa)
        for (bt, db, m) in TEMA[b]:
            f, dur = nf(m), db * BEAT * 1.02
            P.poner("meta", metal(f * 0.5, dur, 1.0, brillo=1.0, corte=1800), tb(barra, bt), -0.18)
            P.poner("meta", metal(f, dur, 1.0, brillo=1.0), tb(barra, bt), 0.0)
            if m >= 74:
                P.poner("meta", metal(f * 2, dur, .55, brillo=.9, corte=3200), tb(barra, bt), 0.22)
            P.poner("meta", metal(f * 0.25, dur, .5, brillo=.7, corte=700), tb(barra, bt), 0.0)
        # EL OSTINATO de cuerdas en semicorcheas
        for s in range(16):
            f = nf(raiz + 24 + OST[s])
            t0 = tb(barra, s / 4)
            P.poner("cuer", cuerda(f, 0.55 * BEAT / 4, ACC[s]), t0, -0.3 if s % 2 else 0.3)
            P.poner("cuer", cuerda(f * 1.003, 0.55 * BEAT / 4, ACC[s] * .7), t0, 0.3 if s % 2 else -0.3)
        # EL BAJO en corcheas
        for e in range(8):
            off = [0, 0, 0, 12, 0, 0, 7, 0][e]
            P.poner("bajo", bajo(nf(raiz + off), 0.6 * BEAT / 2, [.9, .6, .8, .7][e % 4]), tb(barra, e / 2))
        compas_de_guerra(barra, acorde, denso=(b >= 4), bombo4=(b >= 4), meta_gong=(b % 4 == 0))
        if b >= 2:
            P.poner("bat", caja(1.0), tb(barra, 1), -0.12); P.poner("bat", caja(.95), tb(barra, 3), 0.12)
        if b in (3, 7, 11):
            redoble(barra, 3, 4, .125, .3, .8)
        # EL CORO en acordes abiertos (quinta + octava) desde A2
        if b >= 4:
            r = notas[0] + 12
            P.poner("coro", coro([nf(r), nf(r + 7), nf(r + 12)], BAR * 0.98, .55, semilla=b), tb(barra), -0.3)
            P.poner("coro", coro([nf(r), nf(r + 7), nf(r + 12)], BAR * 0.98, .55, semilla=b + 50), tb(barra), 0.3)
    P.poner("bat", boom(.6), tb(8), 0.0)


# ═══════════════════════════ TEMA B (60–100 s) ════════════════════════════
CLUSTERS = [(0, 4, [72, 73, 74, 75, 76, 77, 80, 81], .55), (4, 8, [74, 75, 76, 77, 78, 79, 82, 83], .7),
            (8, 12, [73, 74, 75, 76, 77, 78, 79, 80, 81, 85], .85), (12, 16, [73, 74, 75, 76, 77, 78, 79, 80, 81, 85], 1.0)]


def tema_b():
    g = np.random.default_rng(77)
    # 1) el ostinato TROPIEZA (2 compases) y muere; el pulso pierde golpes
    for b in range(2):
        barra = 24 + b
        for s in range(16):
            if g.random() < 0.7 - 0.35 * b:
                f = nf(62 + OST[s]) * 2 ** (-0.004 * (s + 16 * b) / 32)
                P.poner("cuer", cuerda(f, 0.55 * BEAT / 4, ACC[s] * .8), tb(barra, s / 4), -0.3 if s % 2 else 0.3)
        for bt, v in TAIKO_A:
            if g.random() < 0.6 - 0.3 * b:
                P.poner("bat", taiko(v * .8, 62), tb(barra, bt))
        P.poner("bajo", bajo(nf(38), 2 * BAR, .8), tb(barra))
    # 2) el bajo largo camina al TRITONO (D2 → Ab1) con paso bajo que se abre
    for (b0, b1, voces, vel) in CLUSTERS:
        raiz = 38 if (b0 // 4) % 2 == 0 else 32       # Ab1 = MIDI 32
        for k in range(b1 - b0):
            P.poner("bajo", bajo(nf(raiz), BAR * 1.05, .9), tb(24 + b0 + k))
        for v, m in enumerate(voces):
            pan = -0.8 + 1.6 * v / (len(voces) - 1)
            P.poner("cuer", voz_cluster(nf(m), (b1 - b0) * BAR + 0.8, vel, semilla=200 + b0 * 10 + v), tb(24 + b0) - 0.4, pan)
    # 3) los PULSOS IRREGULARES 7:5:3 — 12 compases (192 semicorcheas) = 105 unidades exactas
    u = 192.0 / 105.0
    for k in range(15):
        P.poner("bat", taiko(.55 + .35 * np.sin(k * 1.3), 50), tb(28) + (k * 7 * u) * BEAT / 4, -0.4)
        if k % 4 == 0:
            P.poner("bat", boom(.35), tb(28) + (k * 7 * u) * BEAT / 4)
    for k in range(21):
        P.poner("bat", taiko(.45 + .3 * np.cos(k * 0.9), 68), tb(28) + (k * 5 * u) * BEAT / 4, 0.0)
    for k in range(35):
        P.poner("bat", taiko(.3 + .3 * np.sin(k * 0.7), 84), tb(28) + (k * 3 * u) * BEAT / 4, 0.4)
    # 4) campanas inharmónicas (1,41) y gritos
    for (b, bt, m, v) in [(1, 0, 74, .5), (4, 2, 80, .55), (6, 0, 87, .5), (9, 1, 69, .5), (12, 0, 86, .6), (14, 2, 68, .55)]:
        P.poner("fx", campana_inharmonica(nf(m), 7.0, v), tb(24 + b, bt), 0.3 if b % 2 else -0.3, envio=1.2)
    P.poner("fx", grito(2 * BAR, 300, 2600, .5, 1), tb(29), -0.3)
    P.poner("fx", grito(2 * BAR, 300, 2600, .5, 2), tb(29), 0.3)
    P.poner("fx", grito(4 * BAR, 200, 8000, 1.0, 3), tb(36), -0.35)
    P.poner("fx", grito(4 * BAR, 200, 8000, 1.0, 4), tb(36), 0.35)
    P.poner("fx", gong(.5, 48), tb(36))


# ═══════════════════════════ CLÍMAX (100–150 s) ═══════════════════════════
def climax():
    for b in range(20):
        barra = 40 + b
        if b < 14:
            acorde = PROG[b]
        else:
            acorde = ["Dm", "A", "Bb", "A", "Dm", "Dm"][b - 14]
        notas, raiz = ACORDES[acorde]
        for (bt, db, m) in TEMA[b]:
            f, dur = nf(m), db * BEAT * 1.02
            P.poner("meta", metal(f * 0.5, dur, 1.0, 1.3, 2200), tb(barra, bt), -0.18)
            P.poner("meta", metal(f, dur, 1.0, 1.3, 3000), tb(barra, bt))
            P.poner("meta", metal(f * 2, dur, .6, 1.2, 3600), tb(barra, bt), 0.22)
            P.poner("meta", metal(f * 0.25, dur, .6, 1.0, 800), tb(barra, bt))
            if b >= 18:   # la RESOLUCIÓN: las cuerdas doblan al unísono
                P.poner("cuer", cuerda(f * 2, 2 * BAR, .8, 1.0), tb(barra, bt), -0.4)
                P.poner("cuer", cuerda(f * 2, 2 * BAR, .8, 1.0), tb(barra, bt), 0.4)
        if b < 18:   # el ostinato + el doble bombo + los clusters de B
            for s in range(16):
                f = nf(raiz + 24 + OST[s])
                P.poner("cuer", cuerda(f, 0.55 * BEAT / 4, ACC[s] * 1.1), tb(barra, s / 4), -0.3 if s % 2 else 0.3)
                P.poner("cuer", cuerda(f * 1.003, 0.55 * BEAT / 4, ACC[s] * .8), tb(barra, s / 4), 0.3 if s % 2 else -0.3)
            for e in range(8):
                P.poner("bat", bombo(1.0 if e % 2 == 0 else .8), tb(barra, e / 2))
                P.poner("bajo", bajo(nf(raiz + [0, 0, 0, 12, 0, 0, 7, 0][e]), 0.6 * BEAT / 2, [.9, .6, .8, .7][e % 4]), tb(barra, e / 2))
            compas_de_guerra(barra, acorde, denso=True, bombo4=False, meta_gong=(b % 4 == 0))
            P.poner("bat", caja(1.0), tb(barra, 1), -0.12); P.poner("bat", caja(.95), tb(barra, 3), 0.12)
            if b in (3, 7, 11):
                redoble(barra, 3, 4, .125, .35, .9)
            # EL CORO fortissimo: disonante (raiz, +1, tritono, 7ªM) 3 tiempos → la TÓNICA (quinta abierta) al final del compás
            r = 50 + (notas[0] - 50) % 12 * (1 if acorde != "Eb" else 1)
            r = notas[0]
            dis = [nf(r), nf(r + 1), nf(r + 6), nf(r + 11), nf(r + 13)]
            ton = [nf(50), nf(57), nf(62), nf(69)]
            for pan in (-0.45, 0.45):
                P.poner("coro", coro(dis, 3 * BEAT, 1.0, semilla=b * 2 + (pan > 0), ataque=0.07, saturar=2.2), tb(barra), pan)
                P.poner("coro", coro(ton, BEAT * 1.6, 1.0, semilla=b * 2 + 7 + (pan > 0), ataque=0.05, saturar=2.0), tb(barra, 3), pan)
            for v, m in enumerate([74, 75, 76, 77, 78, 80, 81, 82]):
                P.poner("cuer", voz_cluster(nf(m), BAR + 0.6, .42, semilla=300 + v + 10 * (b % 4), arco=0.1), tb(barra), -0.8 + 1.6 * v / 7)
        else:         # b = 18, 19: LA RESOLUCIÓN a la tónica
            for pan in (-0.4, 0.4):
                P.poner("coro", coro([nf(50), nf(53), nf(57), nf(62), nf(69)], 2.5 * BAR, 1.0, semilla=900 + b + (pan > 0), ataque=0.08, saturar=2.0), tb(barra), pan)
            if b == 18:
                P.poner("bat", gong(1.0, 55), tb(barra)); P.poner("bat", boom(1.0), tb(barra))
                P.poner("bat", timbal(nf(38), 1.0), tb(barra)); P.poner("bat", taiko(1.0, 58), tb(barra))
                P.poner("fx", campana_inharmonica(nf(62), 8.0, .7), tb(barra), 0.0, envio=1.2)
                P.poner("fx", campana_inharmonica(nf(74), 8.0, .5), tb(barra, 1), -0.3, envio=1.2)
                P.poner("bajo", bajo(nf(38), BAR, 1.0), tb(barra))
    for (b, bt, m, v) in [(2, 0, 74, .5), (9, 2, 80, .55), (14, 0, 87, .6)]:
        P.poner("fx", campana_inharmonica(nf(m), 6.0, v), tb(40 + b, bt), 0.3 if b % 2 else -0.3, envio=1.0)
    P.poner("fx", grito(2 * BAR, 400, 5000, .6, 5), tb(54), -0.3)
    P.poner("fx", grito(2 * BAR, 400, 5000, .6, 6), tb(54), 0.3)
    P.poner("bat", boom(1.0), tb(40))


# ═══════════════════════════ CIERRE → LOOP (150–180 s) ════════════════════
def cierre():
    P.poner("bat", taiko(.7, 60), tb(60)); P.poner("bat", taiko(.5, 56), tb(61, 2)); P.poner("bat", taiko(.4, 54), tb(63))
    for pan in (-0.35, 0.35):   # el coro se apaga sobre la tónica abierta
        P.poner("coro", coro([nf(50), nf(57), nf(62)], 3 * BAR, .6, semilla=950 + (pan > 0), ataque=0.3, saturar=1.2), tb(60), pan)
    P.poner("meta", metal(nf(50), 2 * BAR, .5, .6, 900), tb(60))
    P.poner("fx", campana_inharmonica(nf(74), 8.0, .35), tb(65), 0.3, envio=1.3)   # la campana lejana (la del intro, una octava arriba)
    # el corazón vuelve y DESACELERA 96 → 50 BPM; su último golpe queda a 1,2 s del primer golpe del intro (el seam)
    golpes, tt = [], 179.05
    while tt > 160.0:
        golpes.append(tt)
        tt -= 0.625 + (1.2 - 0.625) * float(np.clip((tt - 160.0) / 16.0, 0, 1))
    for g in sorted(golpes):
        P.poner("bajo", latido(.55 + 0.3 * (g - 160) / 19, doble=(179.05 - g < 0 or (g > 172))), g, -0.04)


# ═══════════════════════════ LOS LECHOS (circulares) ═══════════════════════
def lechos():
    t = np.arange(N) / SR
    elev = env_periodica([(0, 0), (55, .1), (60, .35), (100, 1.0), (104, .25), (150, .12), (160, .05), (180, 0)], 1.0)
    nivel_sus = env_periodica([(0, .45), (20, .5), (60, .6), (100, 1.0), (104, .35), (150, .3), (165, .42), (180, .45)], 1.0)
    F1 = 450 + 600 * elev + 60 * np.sin(2 * np.pi * round(3 * DUR) * t / DUR)
    F2 = 1100 + 1700 * elev + 120 * np.sin(2 * np.pi * round(2.1 * DUR) * t / DUR + 1)
    sus = np.zeros((N, 2))
    for ch, semi in ((0, 11), (1, 12)):
        r = 0.7 * ruido_periodica(10) + 0.7 * ruido_periodica(semi)
        s = 1.0 * fv_circular(r, F1, 0.5) + 0.5 * fv_circular(r, F2, 0.4)
        s = s + 0.12 * pasa_banda(np.concatenate([r[-HIST:], r]), 2400, 4200)[HIST:]
        sus[:, ch] = norm(s, "rms") * env_silabica(semi + 20) * nivel_sus
    P.capa("fx", sus * 0.055, envio=0.9)
    # LA BRUMA: ruido pardo periódico, paso bajo 320 Hz de 4.º orden EN EL DOMINIO DE LA FRECUENCIA
    # (fase cero y circular: la respuesta del Butterworth de 2.º orden, 1/sqrt(1+(f/fc)^4), sin borde)
    bruma = np.zeros((N, 2))
    resp = 0.5 + 0.5 * np.sin(2 * np.pi * round(DUR / 11.0) * t / DUR) * np.sin(2 * np.pi * round(DUR / 7.0) * t / DUR + 0.7)
    niv = env_periodica([(0, .7), (20, .5), (60, .8), (100, .9), (150, 1.0), (165, .8), (180, .7)], 1.0)
    ff = np.fft.rfftfreq(N, 1.0 / SR)
    for ch, semi in ((0, 21), (1, 22)):
        Xb = np.fft.rfft(ruido_periodica(semi, 1.0)) / np.sqrt(1 + (ff / 320.0) ** 4)
        bruma[:, ch] = np.fft.irfft(Xb, n=N) * resp * niv
    P.capa("fx", bruma * 0.035, envio=0.6)


# ═══════════════════════════ EL MASTER CIRCULAR ════════════════════════════
def reverb_circular(envio, t60=2.8, cola=3.5, nivel=0.42):
    mono = envio.mean(axis=1)
    out = np.zeros((N, 2))
    X = np.fft.rfft(mono)
    for ch, semi in ((0, 61), (1, 62)):
        ir = impulso_sala(cola, t60, 0.03, 5500, 5, rng=np.random.default_rng(semi))
        hum = np.fft.irfft(X * np.fft.rfft(ir, N), n=N)
        out[:, ch] = hum * (_rms(mono) / _rms(hum)) * nivel
    return out


def filtro_fft(x, respuesta):
    X = np.fft.rfft(x)
    return np.fft.irfft(X * respuesta(np.fft.rfftfreq(N, 1.0 / SR)), n=N)


def limitador_circular(x, techo=0.72, mira=0.003, hold=0.04, release=0.09):
    pico = np.abs(x).max(axis=1)
    w = max(1, int(mira * SR))
    req = np.minimum(1.0, techo / (maximum_filter1d(pico, 2 * w + 1, mode="wrap") + 1e-9))
    h = max(1, int(hold * SR))
    mant = -maximum_filter1d(-req, 2 * h + 1, mode="wrap")
    M = int(release * 8 * SR)
    b, a = [1 - math.exp(-1.0 / (release * SR))], [1, -math.exp(-1.0 / (release * SR))]
    rel = sps.lfilter(b, a, np.concatenate([mant[-M:], mant]))[M:]
    g = suavizar_circular(np.minimum(mant, rel), 0.002)
    return x * g[:, None]


def true_peak_4x(x, bloque=1 << 21, solape=1 << 14):
    """Pico verdadero a 4×: interpolación ideal (espectro rellenado con ceros → señal 4× más larga),
    en bloques con solape: la misma medida que la FFT completa, con poca memoria (equipo de 4 GB)."""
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
    print(f"«AETHON SELLADO» · {BPM} BPM · {N_BARS} compases · {DUR:.3f} s · {N} muestras")
    for nombre, fn in (("intro", intro), ("tema A", tema_a), ("tema B", tema_b), ("clímax", climax),
                       ("cierre", cierre), ("lechos", lechos)):
        tini = time.time()
        fn()
        print(f"  {nombre:7s} sintetizado en {time.time() - tini:6.1f} s", flush=True)
    GAN = dict(bat=1.0, bajo=0.9, meta=0.75, cuer=0.55, coro=0.6, fx=1.0)
    informe = {"pista": "AethonSellado", "bpm": BPM, "tonalidad": "Re frigio/menor", "muestras": N,
               "secciones": [{"nombre": n, "compases": [b0, b1], "t0": tb(b0), "t1": tb(b1)} for n, b0, b1 in SECCIONES],
               "buses": {}}
    envio = P.b.pop("envio")
    mix = np.zeros((N, 2))
    for k, g in GAN.items():
        st = P.b.pop(k).astype(np.float64) * g
        informe["buses"][k] = {n: round(db(_rms(st[i0:i1])), 1) for n, b0, b1 in SECCIONES for i0, i1 in [(int(tb(b0) * SR), int(tb(b1) * SR))]}
        mix += st
        del st
    print("  la sala (convolución circular)…")
    mix += reverb_circular(envio.astype(np.float64))
    del envio
    f = np.fft.rfftfreq(N, 1.0 / SR)
    with np.errstate(divide="ignore"):
        hp = np.where(f > 0, 1 / np.sqrt(1 + (24.0 / np.maximum(f, 1e-6)) ** 6), 0.0)
    lp = np.where(f <= 17500, 1.0, np.where(f >= 19000, 0.0, 0.5 + 0.5 * np.cos(np.pi * (f - 17500) / 1500)))
    for ch in (0, 1):
        mix[:, ch] = filtro_fft(mix[:, ch], lambda _: hp * lp)
    mix /= np.abs(mix).max()
    mix = np.tanh(mix * 1.35) / 1.35
    mix = limitador_circular(mix)
    # EL TECHO: pico verdadero (4×) del WAV a −1,3 dBFS; el OGG se verifica y se corrige
    objetivo = 10 ** (-1.3 / 20)
    for intento in range(4):
        mix *= objetivo / true_peak_4x(mix)
        wav = "/home/z/my-project/download/Musica_AethonSellado_v6.189.wav"
        os.makedirs(os.path.dirname(wav), exist_ok=True)
        import soundfile as sf
        sf.write(wav, _pcm16(mix), SR, subtype="PCM_16")
        ogg = os.path.join(RAIZ, "AethonMod/Music/AethonSellado.ogg")
        subprocess.run(["ffmpeg", "-y", "-v", "error", "-i", wav, "-c:a", "libvorbis", "-q:a", a.q, ogg], check=True)
        raw = subprocess.run(["ffmpeg", "-v", "error", "-i", ogg, "-f", "f32le", "-acodec", "pcm_f32le", "-"], check=True, capture_output=True).stdout
        dec = np.frombuffer(raw, dtype=np.float32).reshape(-1, 2).astype(np.float64)
        tp = true_peak_4x(dec)
        print(f"  intento {intento}: OGG {len(dec)} muestras · true peak {db(tp):+.2f} dBFS · {os.path.getsize(ogg)/1e6:.2f} MB")
        del dec
        if db(tp) <= -1.0:
            break
        objetivo *= 10 ** ((-1.05 - db(tp)) / 20)
    informe["true_peak_ogg_dbfs"] = round(db(tp), 2)
    informe["ogg_bytes"] = os.path.getsize(ogg)
    with open(os.path.join(AQUI, "musica_aethonsellado_v6189.json"), "w", encoding="utf-8") as fh:
        json.dump(informe, fh, ensure_ascii=False, indent=1)
    for k, v in informe["buses"].items():
        print(f"  bus {k:5s} RMS por sección (dBFS):", v)
    print("LISTO —", ogg, "·", wav)


if __name__ == "__main__":
    main()
