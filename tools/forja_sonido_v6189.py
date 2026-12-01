#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
forja_sonido_v6189.py — LA FORJA DE SONIDO de la casa (v6.189).

Antes existían tres scripts de un solo uso (gen_sonido_v6564 / v6565 / rayo_v6550) y el
script que hizo los sonidos de la Gigante nunca se subió a GitHub. Esta forja es LA
herramienta: UN motor (numpy + scipy) para sintetizar efectos de sonido y UNA puerta de
calidad (QC) que decodifica el archivo REAL exportado (wav u ogg) y lo mide.

Motor (vectorizado, 44.1 kHz, estéreo):
  · osciladores band-limited: seno, sierra y cuadrada con polyBLEP, triángulo, FM
  · ruido blanco / rosa / pardo
  · envolventes ADSR, golpe exponencial, globo suave, ventana con bordes de coseno
  · filtros Butterworth fijos y VARIABLES en el tiempo (overlap-add sin costuras)
  · banco de bandas con ganancias por tiempo, barridos de ruido
  · sala sintética «por bloques» (reflexiones tempranas + cola partida en tramos cada vez
    más oscuros con cruces exactos; L/R decorrelacionados), eco, coro, panorámica, Haas
  · master: HP + DC, normalización a techo, limitador suave, fundidos, dither TPDF
  · exportación WAV 16 bits y OGG Vorbis (ffmpeg)

Línea de tiempo: leer_constantes() saca los `const` REALES del .cs y los pasa a segundos
(60 ticks = 1 s) → cada acto del sonido cae en el tick exacto de la animación.

QC (qc_sonido): decodifica el archivo exportado y mide duración, pico, recortes, DC,
clics de inicio/fin, fundido final, RMS, cresta, TONO PURO SOSTENIDO (el pitido de la
lección v6.56.5), centroide espectral inicial/final, energía de agudos (anti-fatiga),
ataque, silencios interiores, correlación estéreo y — si la spec trae `actos` — que cada
acto tenga su ataque dentro de la tolerancia.

Uso:
  python3 tools/forja_sonido_v6189.py --qc a.wav b.ogg [--hoja hoja.png] [--json inf.json]
  from forja_sonido_v6189 import Forja, qc_sonido, leer_constantes, ticks
"""
import argparse
import hashlib
import json
import math
import os
import re
import subprocess
import sys

import numpy as np
from scipy import signal

SR = 44100
TICKS = 60.0  # Terraria: 60 ticks por segundo


# ════════════════════════════ osciladores ════════════════════════════
def _fase(f, t, fase=0.0):
    """Fase 0..1 de una frecuencia f (escalar o arreglo por muestra) sobre el tiempo t."""
    f = np.asarray(f, dtype=np.float64)
    t = np.asarray(t, dtype=np.float64)
    if f.ndim == 0:
        return (fase + f * t) % 1.0
    return (fase + np.cumsum(f) / SR) % 1.0


def _polyblep(ph, dt):
    dt = np.broadcast_to(np.asarray(dt, dtype=np.float64), ph.shape)
    y = np.zeros_like(ph)
    m = ph < dt
    if m.any():
        x = ph[m] / dt[m]
        y[m] = x + x - x * x - 1.0
    m = ph > 1.0 - dt
    if m.any():
        x = (ph[m] - 1.0) / dt[m]
        y[m] = x * x + x + x + 1.0
    return y


def seno(f, t, fase=0.0):
    return np.sin(2.0 * np.pi * _fase(f, t, fase))


def sierra(f, t, fase=0.0):
    """Sierra band-limited (polyBLEP): sin aliasing audible even en los agudos."""
    ph = _fase(f, t, fase)
    return 2.0 * ph - 1.0 - _polyblep(ph, np.asarray(f, dtype=np.float64) / SR)


def cuadrada(f, t, fase=0.0):
    return sierra(f, t, fase) - sierra(f, t, fase + 0.5)


def triangulo(f, t, fase=0.0):
    ph = _fase(f, t, fase)
    return 4.0 * np.abs(ph - 0.5) - 1.0


def fm(portadora, moduladora, indice, t):
    """FM: sin(2π·fc·t + I·sin(2π·fm·t)). fc, fm e I pueden ser arreglos por muestra."""
    return np.sin(2.0 * np.pi * _fase(portadora, t) + indice * np.sin(2.0 * np.pi * _fase(moduladora, t)))


def campana(f, t, inarmonico=1.0, decaimiento=1.0):
    """Parciales tipo campana (1, 2.0, 2.76, 5.4...) con decaimientos distintos: el brillo de los soles rúnicos."""
    parcial = [(1.0, 1.0, 1.0), (2.0, 0.55, 0.7), (2.76 * inarmonico, 0.4, 0.5), (5.4 * inarmonico, 0.22, 0.3), (8.93 * inarmonico, 0.1, 0.2)]
    y = np.zeros_like(np.asarray(t, dtype=np.float64))
    for k, a, d in parcial:
        y += a * np.sin(2.0 * np.pi * f * k * t) * np.exp(-t / (decaimiento * d))
    return y


# ════════════════════════════ ruido ════════════════════════════
def ruido_blanco(n, rng):
    return rng.standard_normal(n)


def ruido_rosa(n, rng):
    X = np.fft.rfft(rng.standard_normal(n))
    f = np.fft.rfftfreq(n, 1.0 / SR)
    escala = np.zeros_like(f)
    escala[1:] = 1.0 / np.sqrt(f[1:])
    X *= escala
    X[0] = 0.0
    y = np.fft.irfft(X, n)
    return y / (np.max(np.abs(y)) + 1e-12)


def ruido_pardo(n, rng):
    y = np.cumsum(rng.standard_normal(n))
    y = pasa_altos(y, 20.0, 2)
    return y / (np.max(np.abs(y)) + 1e-12)


# ════════════════════════════ envolventes ════════════════════════════
def _recorte(env, n):
    if len(env) >= n:
        return env[:n]
    return np.concatenate([env, np.zeros(n - len(env))])


def adsr(n, ataque, caida, sostener, liberacion, curva=1.0):
    """ADSR en segundos; si no cabe en n se reparte proporcionalmente."""
    A, D, R = max(1, int(ataque * SR)), max(0, int(caida * SR)), max(1, int(liberacion * SR))
    if A + D + R > n:
        k = n / float(A + D + R)
        A, D, R = max(1, int(A * k)), int(D * k), max(1, int(R * k))
    S = max(0, n - A - D - R)
    env = np.concatenate([
        np.linspace(0.0, 1.0, A, endpoint=False),
        np.linspace(1.0, sostener, D, endpoint=False) if D else np.zeros(0),
        np.full(S, sostener),
        np.linspace(sostener, 0.0, R),
    ])
    return _recorte(env ** curva, n)


def golpe(n, tau, ataque=0.002, curva=1.0):
    """Sube en `ataque` s y decae con constante tau (exponencial)."""
    t = np.arange(n) / SR
    env = np.exp(-t / tau) ** curva
    a = max(1, int(ataque * SR))
    env[:a] *= np.linspace(0.0, 1.0, a)
    return env


def globo(n, centro, ancho, potencia=1.0):
    """Bump suave (coseno elevado) centrado en `centro` s, semiancho `ancho` s."""
    t = np.arange(n) / SR
    x = np.clip((t - centro) / max(ancho, 1e-6), -1.0, 1.0)
    return (0.5 * (1.0 + np.cos(np.pi * x))) ** potencia


def ventana(n, inicio, fin, borde=0.01):
    """1 entre inicio y fin (s) con bordes en coseno elevado de `borde` s."""
    t = np.arange(n) / SR
    b = max(borde, 1e-4)
    sube = np.clip((t - inicio) / b, 0.0, 1.0)
    baja = np.clip((fin - t) / b, 0.0, 1.0)
    return (0.5 - 0.5 * np.cos(np.pi * sube)) * (0.5 - 0.5 * np.cos(np.pi * baja))


def _suavizar(g, ancho):
    """Convolución con un núcleo Hann normalizado (los cruces complementarios suman 1 exacto)."""
    ancho = max(3, int(ancho) | 1)
    nucleo = np.hanning(ancho)
    nucleo /= nucleo.sum()
    return np.convolve(g, nucleo, mode="same")


# ════════════════════════════ filtros ════════════════════════════
def _sos(tipo, fc, orden=2, fc2=None):
    nyq = SR / 2.0
    if tipo == "band":
        lo = max(10.0, min(fc, nyq * 0.96))
        hi = max(lo * 1.05, min(fc2 if fc2 else fc * 2.0, nyq * 0.98))
        return signal.butter(orden, [lo / nyq, hi / nyq], btype="band", output="sos")
    fc = max(10.0, min(fc, nyq * 0.98))
    return signal.butter(orden, fc / nyq, btype=tipo, output="sos")


def pasa_bajos(x, fc, orden=2, bidireccional=False):
    sos = _sos("low", fc, orden)
    return signal.sosfiltfilt(sos, x) if bidireccional else signal.sosfilt(sos, x)


def pasa_altos(x, fc, orden=2, bidireccional=False):
    sos = _sos("high", fc, orden)
    return signal.sosfiltfilt(sos, x) if bidireccional else signal.sosfilt(sos, x)


def pasa_banda(x, f1, f2, orden=2, bidireccional=False):
    sos = _sos("band", f1, orden, f2)
    return signal.sosfiltfilt(sos, x) if bidireccional else signal.sosfilt(sos, x)


def filtro_variable(x, tipo, fc, orden=2, octavas=1.0, bloque=4096):
    """
    Filtro con frecuencia de corte por muestra, SIN costuras: overlap-add de bloques
    (solo se usa la segunda mitad de cada bloque, donde el filtro ya se asentó, con una
    ventana Hann y solape del 50 % → la suma de pesos es constante).
      tipo: 'low' | 'high' | 'band' (band: fc es el centro y `octavas` el ancho)
    """
    x = np.asarray(x, dtype=np.float64)
    fc = np.broadcast_to(np.asarray(fc, dtype=np.float64), x.shape)
    B = bloque
    H = B // 4
    pad0 = B // 2
    n = len(x)
    relleno = np.concatenate([np.zeros(pad0), x, np.zeros(B + H)])
    fcr = np.concatenate([np.full(pad0, fc[0]), fc, np.full(B + H, fc[-1])])
    N = len(relleno)
    sal = np.zeros(N)
    peso = np.zeros(N)
    w = np.hanning(B // 2)

    def un_filtro(fmed):
        fmed = float(max(fmed, 15.0))
        if tipo == "band":
            return _sos("band", fmed, orden, fmed * 2.0 ** (octavas / 2.0))
        return _sos(tipo, fmed, orden)

    ultimo = 0
    for i0 in range(0, N - B + 1, H):
        fmed = float(np.median(fcr[i0 + B // 2: i0 + B]))
        y = signal.sosfilt(un_filtro(fmed), relleno[i0:i0 + B])
        sal[i0 + B // 2: i0 + B] += y[B // 2:] * w
        peso[i0 + B // 2: i0 + B] += w
        ultimo = i0
    # lo que ningún bloque asentado cubrió (arranque y cola): filtro directo con el corte local
    sal[:B // 2] = signal.sosfilt(un_filtro(fcr[0]), relleno[:B // 2])
    fin = ultimo + B
    if fin < N:  # cola que ningún bloque asentó: filtro directo con el corte final (solo es relleno)
        tramo = relleno[fin - B // 2:]
        sal[fin:] = signal.sosfilt(un_filtro(fcr[-1]), tramo)[B // 2:]
        peso[fin:] = 1.0
    ok = peso > 0.3
    sal[ok] /= peso[ok]
    return sal[pad0: pad0 + n]


def banco_bandas(x, bordes, ganancias, borde_cruce=0.02):
    """
    Banco de bandas: `bordes` = [f0, f1, ..., fk] y `ganancias` = arreglo (k-1, n) por muestra
    (o lista de (k-1) arreglos). Cada banda se filtra fija y se mezcla con su ganancia →
    barridos y «aperturas» de ruido totalmente vectorizados y sin costuras.
    """
    x = np.asarray(x, dtype=np.float64)
    G = np.asarray(ganancias, dtype=np.float64)
    if G.ndim == 1:
        G = G[None, :]
    sal = np.zeros_like(x)
    nyq = SR / 2.0
    for k in range(len(bordes) - 1):
        lo = max(10.0, bordes[k])
        hi = min(nyq * 0.98, bordes[k + 1])
        if hi <= lo * 1.02:
            banda = x
        else:
            banda = signal.sosfilt(_sos("band", lo, 2, hi), x)
        sal += banda * G[k]
    return sal


# ════════════════════════════ efectos ════════════════════════════
def panoramica(mono, pan=0.0):
    """Panorámica de potencia constante (pan −1 izq … +1 der; puede ser arreglo por muestra)."""
    mono = np.asarray(mono, dtype=np.float64)
    pan_a = np.asarray(pan, dtype=np.float64)
    if pan_a.ndim == 0:
        pan_a = np.full(len(mono), float(pan_a))
    a = (pan_a + 1.0) * np.pi / 4.0
    return np.stack([mono * np.cos(a), mono * np.sin(a)], axis=1)


def tanh(x, ganancia=1.5):
    """Saturación suave simétrica, normalizada a la misma amplitud pico."""
    x = np.asarray(x, dtype=np.float64)
    p = np.max(np.abs(x)) + 1e-12
    y = np.tanh(x / p * ganancia) / math.tanh(ganancia) * p
    return y


def coro(x, retardo_ms=14.0, profundidad=0.5, velocidad=0.5, mezcla=0.5):
    """Retardo modulado (un voto): engrosa un tono sin mover su altura."""
    x = np.asarray(x, dtype=np.float64)
    n = len(x)
    t = np.arange(n) / SR
    d = (retardo_ms / 1000.0) * (1.0 + profundidad * np.sin(2.0 * np.pi * velocidad * t)) * SR
    idx = np.arange(n) - d
    y = np.interp(idx, np.arange(n), x, left=0.0, right=0.0)
    return (1.0 - mezcla) * x + mezcla * y


def eco(x, retardo, retroalimentacion=0.35, pasadas=4, tono=4000.0):
    """Eco con retroalimentación y cola (devuelve n + pasadas·retardo)."""
    x = np.asarray(x, dtype=np.float64)
    d = int(retardo * SR)
    y = np.zeros(len(x) + d * pasadas)
    y[: len(x)] = x
    g = retroalimentacion
    for k in range(1, pasadas + 1):
        y[k * d: k * d + len(x)] += (g ** k) * pasa_bajos(x, tono, 1)
    return y


def impulso_sala(dur=2.0, t60=1.5, predelay=0.02, oscuridad=7000.0, bloques=5, reflexiones=10, rng=None):
    """
    Sala sintética «por bloques»:
      · reflexiones tempranas discretas en los primeros 70 ms (después del predelay)
      · cola = ruido × decaimiento exponencial (−60 dB en t60), partida en `bloques` tramos
        con cruces en coseno elevado; cada tramo se filtra más oscuro → la cola se va
        apagando hacia los graves como en una sala real (nunca un muro de ruido brillante).
    """
    rng = rng if rng is not None else np.random.default_rng(1)
    n = int(dur * SR)
    t = np.arange(n) / SR
    cola = rng.standard_normal(n) * np.exp(-6.9078 * t / t60)
    sal = np.zeros(n)
    bordes = np.linspace(0, n, bloques + 1).astype(int)
    ancho = max(3, int(0.04 * SR))
    for k in range(bloques):
        fc = oscuridad * (1.0 - 0.78 * k / max(1, bloques - 1))
        g = np.zeros(n)
        g[bordes[k]: bordes[k + 1]] = 1.0
        sal += pasa_bajos(cola, max(fc, 120.0), 2) * _suavizar(g, ancho)
    pd = int(predelay * SR)
    ir = np.zeros(n)
    for _ in range(reflexiones):
        tj = rng.uniform(0.003, 0.07)
        aj = rng.uniform(0.25, 0.9) * (1.0 - tj / 0.09)
        ir[pd + int(tj * SR)] += aj * (1 if rng.random() < 0.5 else -1)
    ir[pd:] += sal[: n - pd] * 0.35
    e = np.sqrt(np.sum(ir ** 2))
    return ir / (e + 1e-12)


def sala(x, mezcla=0.3, cola=2.0, t60=1.5, predelay=0.02, oscuridad=7000.0, bloques=5, semilla=1):
    """
    Reverb estéreo (L y R con impulsos decorrelacionados → ancho real sin fase invertida).
    x: mono (n,) o estéreo (n, 2). Devuelve (n + cola·SR, 2).
    """
    x = np.asarray(x, dtype=np.float64)
    if x.ndim == 1:
        mono = x
    else:
        mono = x.mean(axis=1)
    base = panoramica(mono, 0.0) if x.ndim == 1 else x
    n = len(mono)
    m = float(np.clip(mezcla, 0.0, 1.0))
    seco = np.zeros((n + int(cola * SR), 2))
    seco[:n] = base * math.sqrt(1.0 - m)
    if m <= 0.0:
        return seco
    for c in range(2):
        ir = impulso_sala(cola + 0.3, t60, predelay, oscuridad, bloques, rng=np.random.default_rng(semilla * 10 + c))
        humedo = signal.fftconvolve(mono, ir)[: len(seco)]
        seco[:, c] += humedo * math.sqrt(m)
    return seco


# ════════════════════════════ master + exportación ════════════════════════════
def master(x, techo_db=-1.0, hp=25.0, fundido_in=0.002, fundido_out=0.03, rms_objetivo_db=None, limitador=True):
    x = np.asarray(x, dtype=np.float64)
    if x.ndim == 1:
        x = panoramica(x, 0.0)
    x = x - x.mean(axis=0, keepdims=True)
    for c in range(x.shape[1]):
        x[:, c] = pasa_altos(x[:, c], hp, 2)
    if rms_objetivo_db is not None:
        r = np.sqrt(np.mean(x ** 2))
        if r > 0:
            x = x * (10.0 ** (rms_objetivo_db / 20.0)) / r
    if limitador:
        p = np.max(np.abs(x))
        if p > 0.7:  # rodilla suave solo en lo que pasa de −3 dB
            a = 0.7
            ax = np.abs(x)
            y = np.where(ax > a, a + (1.0 - a) * np.tanh((ax - a) / (1.0 - a)), ax)
            x = y * np.sign(x)
    p = np.max(np.abs(x))
    if p > 0:
        x = x * (10.0 ** (techo_db / 20.0)) / p
    n = len(x)
    a = min(n, max(1, int(fundido_in * SR)))
    r = min(n, max(1, int(fundido_out * SR)))
    rampa_a = 0.5 - 0.5 * np.cos(np.pi * np.arange(a) / a)
    rampa_r = 0.5 + 0.5 * np.cos(np.pi * np.arange(r) / r)
    x[:a] *= rampa_a[:, None]
    x[n - r:] *= rampa_r[:, None]
    return x


def _pcm16(x):
    """16 bits con dither TPDF (±1 LSB): sin distorsión de cuantización en las colas suaves."""
    y = np.clip(x, -1.0, 1.0 - 1.0 / 32768.0)
    rng = np.random.default_rng(6189)
    d = (rng.random(y.shape) - rng.random(y.shape)) / 32768.0
    return np.round((y + d) * 32767.0).astype(np.int16)


def exportar(x, ruta, techo_db=-1.0, ogg_calidad=5, **kw):
    """Master → WAV 16 bits (y OGG Vorbis si la ruta es .ogg). Devuelve ficha del archivo real."""
    y = master(x, techo_db=techo_db, **kw)
    import soundfile as sf
    ruta = os.path.abspath(ruta)
    os.makedirs(os.path.dirname(ruta), exist_ok=True)
    wav = ruta if ruta.lower().endswith(".wav") else ruta + ".wav"
    sf.write(wav, _pcm16(y), SR, subtype="PCM_16")
    if ruta.lower().endswith(".ogg"):
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", wav, "-c:a", "libvorbis", "-qscale:a", str(ogg_calidad), ruta], check=True)
        if wav != ruta:
            os.remove(wav)
    with open(ruta, "rb") as f:
        datos = f.read()
    return {"ruta": ruta, "md5": hashlib.md5(datos).hexdigest(), "bytes": len(datos), "duracion": round(len(y) / SR, 4)}


# ════════════════════════════ la Forja (mezclador por línea de tiempo) ════════════════════════════
class Forja:
    """Buffer estéreo por duración; cada acto se mezcla en su segundo exacto y queda marcado para el QC."""

    def __init__(self, duracion, semilla=6189):
        self.n = int(round(duracion * SR))
        self.duracion = duracion
        self.t = np.arange(self.n) / SR
        self.buf = np.zeros((self.n, 2))
        self.rng = np.random.default_rng(semilla)
        self.marcas = []

    def mezclar(self, x, t0=0.0, ganancia=1.0, pan=0.0, etiqueta=None):
        x = np.asarray(x, dtype=np.float64)
        if x.ndim == 1:
            x = panoramica(x, pan)
        i0 = int(round(t0 * SR))
        i1 = min(self.n, i0 + len(x))
        if i0 < 0 or i0 >= self.n or i1 <= i0:
            raise ValueError("mezclar fuera del buffer: t0=%.3f dur=%.3f n=%d" % (t0, len(x) / SR, self.n))
        self.buf[i0:i1] += ganancia * x[: i1 - i0]
        if etiqueta:
            self.marcas.append((round(t0, 4), etiqueta))

    def finalizar(self, sala_mezcla=0.0, sala_cola=0.0, **kw):
        """Aplica la sala (si se pide) y devuelve la mezcla cruda (n + cola, 2), SIN master."""
        if sala_mezcla > 0.0 and sala_cola > 0.0:
            return sala(self.buf, mezcla=sala_mezcla, cola=sala_cola, **kw)
        return self.buf.copy()

    def exportar(self, ruta, sala_mezcla=0.0, sala_cola=0.0, techo_db=-1.0, fundido_out=0.03, **kw):
        cruda = self.finalizar(sala_mezcla, sala_cola, **{k: v for k, v in kw.items() if k in ("t60", "predelay", "oscuridad", "bloques", "semilla")})
        ficha = exportar(cruda, ruta, techo_db=techo_db, fundido_out=fundido_out)
        ficha["marcas"] = list(self.marcas)
        return ficha


# ════════════════════════════ línea de tiempo desde el .cs ════════════════════════════
def ticks(n):
    """Ticks de Terraria → segundos."""
    return float(n) / TICKS


def leer_constantes(ruta_cs, nombres=None):
    """Lee los `const` numéricos REALES de un .cs → {nombre: valor}. La línea de tiempo del sonido nace del código."""
    with open(ruta_cs, encoding="utf-8") as f:
        s = f.read()
    sal = {}
    for m in re.finditer(r"const\s+(?:int|float|double)\s+(\w+)\s*=\s*([-+0-9.eEf]+)\s*;", s):
        nombre, valor = m.group(1), m.group(2)
        if nombres is None or nombre in nombres:
            sal[nombre] = float(valor.rstrip("fF"))
    if nombres is not None:
        faltan = [n for n in nombres if n not in sal]
        if faltan:
            raise KeyError("constantes no encontradas en %s: %s" % (ruta_cs, faltan))
    return sal


# ════════════════════════════ QC ════════════════════════════
def decodificar(ruta):
    """Decodifica el archivo REAL (wav u ogg) a f32 estéreo 44.1 kHz → (n, 2)."""
    cmd = ["ffmpeg", "-v", "error", "-i", ruta, "-f", "f32le", "-acodec", "pcm_f32le", "-ac", "2", "-ar", str(SR), "-"]
    r = subprocess.run(cmd, stdout=subprocess.PIPE, stderr=subprocess.PIPE)
    if r.returncode != 0 or len(r.stdout) < 8:
        raise RuntimeError("ffmpeg no pudo decodificar %s: %s" % (ruta, r.stderr.decode("utf-8", "replace")[:300]))
    x = np.frombuffer(r.stdout, dtype=np.float32).reshape(-1, 2).astype(np.float64)
    return x


def _db(v):
    return 20.0 * math.log10(max(float(v), 1e-12))


WIN, HOP = 4096, 2048


def _espectrograma(x):
    """Magnitudes normalizadas: una sinusoide a escala completa mide 1.0 (0 dBFS)."""
    m = x.mean(axis=1) if x.ndim == 2 else x
    if len(m) < WIN:
        m = np.concatenate([m, np.zeros(WIN - len(m))])
    n_frames = 1 + (len(m) - WIN) // HOP
    w = np.hanning(WIN)
    S = np.empty((n_frames, WIN // 2 + 1))
    for i in range(n_frames):
        S[i] = np.abs(np.fft.rfft(m[i * HOP: i * HOP + WIN] * w)) / (WIN / 4.0)
    return S


def _envelope_rms(x, ventana_s=0.005, paso_s=0.001):
    m = x.mean(axis=1) if x.ndim == 2 else x
    w = max(1, int(ventana_s * SR))
    p = max(1, int(paso_s * SR))
    n = 1 + max(0, (len(m) - w)) // p
    e = np.array([np.sqrt(np.mean(m[i * p: i * p + w] ** 2)) for i in range(n)])
    return e, p / SR


def _tono_puro(S, desde_s=0.0, f_min=700.0, umbral_db=18.0, min_duracion_s=0.3, piso_db=-60.0, aislamiento_db=12.0):
    """Tono puro sostenido (un pitido): una línea espectral ≥ piso_db (absoluto) que sobresale ≥ umbral dB
    de la mediana de su entorno Y no está enterrada bajo otros componentes (a ≤ aislamiento_db del máximo
    del frame), en el mismo bin (±3) durante ≥ min_duracion_s. Un parcial de campana 20 dB por debajo de su
    fundamental NO es un pitido; una sinusoide sola o sobre ruido sí.
    Devuelve (peor_prominencia_db, freq_hz, t_s, sostenido)."""
    from scipy.ndimage import median_filter
    f = np.fft.rfftfreq(WIN, 1.0 / SR)
    db = 20.0 * np.log10(S + 1e-9)
    med = median_filter(db, size=(1, 41), mode="nearest")
    prom = db - med
    prom[db < piso_db] = -99.0  # una línea a −95 dBFS es ruido numérico del códec, no un pitido
    prom[:, f < f_min] = -99.0
    max_frame = db.max(axis=1)
    i0 = int(desde_s * SR / HOP)
    if i0 >= len(prom):
        return -99.0, 0.0, 0.0, False
    peor = -99.0
    f_peor, t_peor = 0.0, 0.0
    sostenido = False
    racha = 0
    bin_ant = -1
    for i in range(i0, len(prom)):
        b = int(np.argmax(prom[i]))
        v = float(prom[i, b])
        aislado = (max_frame[i] - db[i, b]) <= aislamiento_db
        if v > peor:
            peor, f_peor, t_peor = v, float(f[b]), i * HOP / SR
        if v >= umbral_db and aislado and (bin_ant < 0 or abs(b - bin_ant) <= 3):
            racha += 1
        else:
            racha = 1 if (v >= umbral_db and aislado) else 0
        bin_ant = b
        if racha * HOP / SR >= min_duracion_s:
            sostenido = True
    return peor, f_peor, t_peor, sostenido


def qc_sonido(ruta, espec=None, silencioso=False):
    """
    La puerta de calidad de un efecto. `espec` (dict, todo opcional):
      duracion, tol_duracion · pico_max_db, pico_min_db · rms_min_db, rms_max_db
      cresta_min_db, cresta_max_db · max_agudos (fracción de energía > 7 kHz)
      max_silencio (s, hueco interior < −60 dBFS) · ataque_min_s
      tono_puro_db (umbral de prominencia; False apaga la prueba) · tono_puro_desde_s
      centroide_inicial (mín, máx Hz) · centroide_final (mín, máx Hz)
      correlacion_min · fundido_fin_db (RMS de los últimos 10 ms ≤ esto)
      actos [(s, etiqueta), ...] · tol_actos (s) · fraccion_acto (fracción del mayor ataque global)
      descripcion
    Devuelve {"ok", "fallos", "avisos", "medidas", "actos"}.
    """
    espec = dict(espec or {})
    x = decodificar(ruta)
    n = len(x)
    dur = n / SR
    medidas, fallos, avisos = {}, [], []

    def chk(nombre, cond, valor, limite, detalle=""):
        medidas[nombre] = valor
        if not cond:
            (avisos if (espec.get(nombre + "_aviso") or silencioso) else fallos).append("%s=%s (límite %s) %s" % (nombre, valor, limite, detalle))

    mono = x.mean(axis=1)
    pico = float(np.max(np.abs(x)))
    rms = float(np.sqrt(np.mean(x ** 2)))
    dur_esp = espec.get("duracion")
    tol = espec.get("tol_duracion", 0.15)
    if dur_esp is not None:
        chk("duracion", dur_esp - 0.03 <= dur <= dur_esp + tol, round(dur, 3), "%.3f±%.2f" % (dur_esp, tol))
    else:
        medidas["duracion"] = round(dur, 3)
    # los códecs con pérdida sobrepasan el techo unas décimas: se mide contra el techo real + 0.3 dB
    techo = espec.get("pico_max_db", -1.0) + (0.3 if ruta.lower().endswith((".ogg", ".mp3")) else 0.0)
    chk("pico_db", _db(pico) <= techo + 1e-6 and _db(pico) >= espec.get("pico_min_db", -9.0), round(_db(pico), 2), "[%s, %s]" % (espec.get("pico_min_db", -9.0), techo))
    recortes = int(np.sum(np.abs(x) >= 0.999))
    chk("recortes", recortes == 0, recortes, "0")
    dc = float(np.max(np.abs(x.mean(axis=0))))
    chk("dc", dc < 0.005, round(dc, 4), "<0.005")
    # clic = un escalón: en el primer (y último) cuarto de milisegundo la señal debe estar casi a cero
    a = max(2, int(0.00025 * SR))
    rel = pico + 1e-12
    chk("clic_inicio", float(np.max(np.abs(x[:a]))) / rel < 0.02, round(float(np.max(np.abs(x[:a]))) / rel, 4), "<0.02 relativo al pico")
    chk("clic_fin", float(np.max(np.abs(x[-a:]))) / rel < 0.02, round(float(np.max(np.abs(x[-a:]))) / rel, 4), "<0.02 relativo al pico")
    fin = x[-int(0.01 * SR):]
    chk("fundido_fin_db", _db(np.sqrt(np.mean(fin ** 2))) <= espec.get("fundido_fin_db", -50.0), round(_db(np.sqrt(np.mean(fin ** 2))), 1), "≤%s" % espec.get("fundido_fin_db", -50.0))
    chk("rms_db", espec.get("rms_min_db", -32.0) <= _db(rms) <= espec.get("rms_max_db", -9.0), round(_db(rms), 2), "[%s, %s]" % (espec.get("rms_min_db", -32.0), espec.get("rms_max_db", -9.0)))
    cresta = _db(pico) - _db(rms)
    chk("cresta_db", espec.get("cresta_min_db", 3.0) <= cresta <= espec.get("cresta_max_db", 30.0), round(cresta, 2), "[%s, %s]" % (espec.get("cresta_min_db", 3.0), espec.get("cresta_max_db", 30.0)))
    # ataque: tiempo hasta el 90 % del máximo de la envolvente
    env, paso = _envelope_rms(x)
    ataque = float(np.argmax(env >= 0.9 * env.max()) * paso)
    medidas["ataque_s"] = round(ataque, 4)
    if ataque < espec.get("ataque_min_s", 0.0) - 1e-9:
        fallos.append("ataque_s=%.4f < %.4f" % (ataque, espec["ataque_min_s"]))
    # silencios interiores (solo entre el primer y el último momento audible; la cola final no cuenta)
    calma = env < 10.0 ** (-60.0 / 20.0)
    activo = np.where(~calma)[0]
    interior = calma[activo[0]: activo[-1] + 1] if len(activo) else calma
    mejor = actual = 0
    for c in interior:
        actual = actual + 1 if c else 0
        mejor = max(mejor, actual)
    hueco = mejor * paso
    chk("hueco_interior_s", hueco <= espec.get("max_silencio", 0.5), round(hueco, 3), "≤%s" % espec.get("max_silencio", 0.5))
    # agudos (anti-fatiga)
    X = np.fft.rfft(mono * np.hanning(n))
    f = np.fft.rfftfreq(n, 1.0 / SR)
    e = np.abs(X) ** 2
    agudos = float(e[f > 7000.0].sum() / (e.sum() + 1e-12))
    chk("agudos_ratio", agudos <= espec.get("max_agudos", 0.30), round(agudos, 4), "≤%s" % espec.get("max_agudos", 0.30))
    # tono puro sostenido
    S = _espectrograma(x)
    umbral = espec.get("tono_puro_db", 18.0)
    if umbral is False:
        medidas["tono_puro_db"] = None
    else:
        peor, f_peor, t_peor, sost = _tono_puro(S, espec.get("tono_puro_desde_s", 0.0), umbral_db=float(umbral), min_duracion_s=espec.get("tono_puro_min_s", 0.3))
        medidas["tono_puro_db"] = round(peor, 1)
        medidas["tono_puro_hz"] = round(f_peor, 1)
        medidas["tono_puro_t"] = round(t_peor, 3)
        chk("tono_puro_sostenido", not sost, sost, "False", "prominencia %.1f dB a %.0f Hz en t=%.2f s" % (peor, f_peor, t_peor))
    # centroide espectral inicial / final (tercios)
    fc = np.fft.rfftfreq(WIN, 1.0 / SR)
    tercio = max(1, len(S) // 3)
    def centro(tramo):
        p = S[tramo].sum(axis=0)
        return float((fc * p).sum() / (p.sum() + 1e-12))
    ci, cf = centro(slice(0, tercio)), centro(slice(len(S) - tercio, len(S)))
    medidas["centroide_inicial_hz"], medidas["centroide_final_hz"] = round(ci), round(cf)
    for clave, val in (("centroide_inicial", ci), ("centroide_final", cf)):
        if clave in espec:
            lo, hi = espec[clave]
            chk(clave + "_hz", lo <= val <= hi, round(val), "[%s, %s]" % (lo, hi))
    # estéreo
    if n > 0:
        l, r = x[:, 0], x[:, 1]
        cor = float(np.corrcoef(l, r)[0, 1]) if (np.std(l) > 1e-9 and np.std(r) > 1e-9) else 1.0
        medidas["correlacion_estereo"] = round(cor, 3)
        if np.isnan(cor):
            cor = 0.0
        chk("correlacion_estereo", cor >= espec.get("correlacion_min", -0.3), round(cor, 3), "≥%s" % espec.get("correlacion_min", -0.3))
    # actos: cada marca debe verse en la envolvente dentro de la tolerancia
    #   (t, etiqueta)            → 'ataque': una subida brusca de la envolvente (un golpe, un estallido)
    #   (t, etiqueta, 'hinchazon') → la envolvente SUBE de forma sostenida desde t (un swell, un inhala)
    actos = espec.get("actos")
    informe_actos = []
    if actos:
        subida = np.diff(env)
        tol_a = espec.get("tol_actos", 0.045)
        frac = espec.get("fraccion_acto", 0.12)
        ref = float(np.max(subida))
        for acto in actos:
            t_acto, etiqueta = acto[0], acto[1]
            tipo = acto[2] if len(acto) > 2 else "ataque"
            i1 = max(0, int((t_acto - tol_a) / paso))
            i2 = min(len(subida), int((t_acto + tol_a) / paso) + 1)
            if tipo == "hinchazon":
                # la envolvente tiembla muestra a muestra (ruido) y OSCILA con los subs (< 50 Hz: el
                # período es más largo que la ventana) → media móvil de 60 ms (v6.189: 20 ms daba
                # falsos negativos en el estallido de la Gigante, que lleva un sub de 28 Hz; una
                # hinchazón es una TENDENCIA de ~0,5 s, 60 ms sigue siendo mucho más corta)
                k = max(1, int(0.06 / paso))
                suave = np.convolve(env, np.ones(k) / k, mode="same")
                j = min(len(suave) - 1, int((t_acto + espec.get("hinchazon_s", 0.25)) / paso))
                i0 = min(len(suave) - 1, max(0, int(t_acto / paso)))
                # crece: al menos `hinchazon_min` (30 %) de su nivel final se ganó DENTRO de la ventana,
                # y el nivel final es audible (≥ −40 dB del máximo del archivo)
                crece = float(suave[j] - suave[i0])
                # la TENDENCIA es la correlación de la envolvente suavizada con el tiempo dentro
                # de la ventana (una bruma de ruido tiembla muestra a muestra: contar subidas
                # milimétricas daba 50 % aun con la hinchazón perfecta). ≥ 0,5 = sube de verdad.
                tramo = suave[i0:j + 1]
                if len(tramo) >= 4 and np.std(tramo) > 1e-9:
                    positivas = float(np.corrcoef(np.arange(len(tramo)), tramo)[0, 1])
                else:
                    positivas = 0.0
                if np.isnan(positivas):
                    positivas = 0.0
                ok = (crece >= espec.get("hinchazon_min", 0.3) * suave[j] and suave[j] >= 0.01 * float(env.max())
                      and positivas >= espec.get("hinchazon_tendencia", 0.5))
                informe_actos.append({"t": t_acto, "etiqueta": etiqueta, "tipo": tipo, "crece": round(crece, 4), "tendencia": round(positivas, 2), "ok": ok})
                if not ok:
                    fallos.append("acto '%s' t=%.3f sin hinchazón (crece %.4f, tendencia %.2f)" % (etiqueta, t_acto, crece, positivas))
                continue
            local = float(np.max(subida[i1:i2])) if i2 > i1 else 0.0
            ok = local >= max(frac * ref, 10.0 ** (-45.0 / 20.0) * 0.05)
            informe_actos.append({"t": t_acto, "etiqueta": etiqueta, "tipo": tipo, "subida": round(local, 4), "ok": ok})
            if not ok:
                fallos.append("acto '%s' t=%.3f sin ataque (subida %.4f < %.4f)" % (etiqueta, t_acto, local, frac * ref))
    return {"ruta": ruta, "ok": len(fallos) == 0, "fallos": fallos, "avisos": avisos, "medidas": medidas, "actos": informe_actos}


# ════════════════════════════ hoja de espectrogramas ════════════════════════════
def hoja_espectrogramas(rutas, png, titulo="", cols=2):
    """Hoja de control: forma de onda + espectrograma de cada archivo (una imagen por lote)."""
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    plt.rcParams["font.sans-serif"] = ["DejaVu Sans"]
    plt.rcParams["axes.unicode_minus"] = False
    k = len(rutas)
    filas = int(math.ceil(k / cols))
    fig, ejes = plt.subplots(filas, cols, figsize=(11, 3.1 * filas), squeeze=False, constrained_layout=True)
    for idx, ruta in enumerate(rutas):
        ax = ejes[idx // cols][idx % cols]
        try:
            x = decodificar(ruta)
        except Exception as e:  # la hoja es de control: reporta y sigue
            ax.set_title("%s (no decodifica: %s)" % (os.path.basename(ruta), str(e)[:60]))
            ax.axis("off")
            continue
        m = x.mean(axis=1)
        S = 20.0 * np.log10(_espectrograma(x).T + 1e-6)
        fc = np.fft.rfftfreq(WIN, 1.0 / SR)
        ax.specgram(m, NFFT=1024, Fs=SR, noverlap=768, cmap="magma", vmin=-110, vmax=-20)
        dur = len(m) / SR
        env, paso = _envelope_rms(x)
        ax.plot(np.arange(len(env)) * paso, -70 + 60 * env / (env.max() + 1e-12), color="#7fe0ff", lw=0.9)
        ax.set_ylim(0, 16000)
        ax.set_xlim(0, max(dur, 1e-3))
        ax.set_title("%s · %.2f s" % (os.path.basename(ruta), dur), fontsize=9)
        ax.set_ylabel("Hz")
    fig.suptitle(titulo or "Hoja de control de sonido (v6.189)")
    fig.savefig(png, dpi=80)
    plt.close(fig)
    return png


# ════════════════════════════ CLI ════════════════════════════
def _main(argv):
    ap = argparse.ArgumentParser(description="Forja de sonido v6.189 — QC de efectos exportados")
    ap.add_argument("--qc", nargs="+", required=True, help="archivos (wav/ogg) a medir")
    ap.add_argument("--hoja", help="PNG con forma de onda + espectrograma de cada uno")
    ap.add_argument("--json", help="informe JSON")
    ap.add_argument("--espec", help="JSON con {archivo: {spec}} para las medidas")
    a = ap.parse_args(argv)
    specs = {}
    if a.espec:
        with open(a.espec, encoding="utf-8") as f:
            specs = json.load(f)
    todo_ok = True
    informe = []
    for ruta in a.qc:
        esp = specs.get(os.path.basename(ruta)) or specs.get(os.path.abspath(ruta)) or {}
        try:
            r = qc_sonido(ruta, esp)
        except Exception as e:
            todo_ok = False
            print("✘ %s — ERROR: %s" % (ruta, e))
            informe.append({"ruta": ruta, "ok": False, "error": str(e)})
            continue
        todo_ok = todo_ok and r["ok"]
        m = r["medidas"]
        print("%s %-34s dur %5.2f s · pico %6.2f dB · rms %6.2f dB · cresta %5.2f dB · ataque %6.1f ms · centroides %5d→%5d Hz · agudos %.3f · tono puro %s dB%s · cor %s" % (
            "✔" if r["ok"] else "✘", os.path.basename(ruta), m["duracion"], m["pico_db"], m["rms_db"], m["cresta_db"], m["ataque_s"] * 1000,
            m["centroide_inicial_hz"], m["centroide_final_hz"], m["agudos_ratio"], m["tono_puro_db"],
            (" (a %.0f Hz t=%.2f s)" % (m["tono_puro_hz"], m["tono_puro_t"])) if m.get("tono_puro_db") is not None else "", m.get("correlacion_estereo")))
        for f_ in r["fallos"]:
            print("    ✘ " + f_)
        for f_ in r["avisos"]:
            print("    ⚠ " + f_)
        for ac in r["actos"]:
            print("    %s acto %-12s t=%6.3f s %s" % ("✔" if ac["ok"] else "✘", ac["etiqueta"], ac["t"], ("subida %.4f" % ac["subida"]) if "subida" in ac else ("crece %.4f · tendencia %.2f" % (ac["crece"], ac["tendencia"]))))
        informe.append(r)
    if a.hoja:
        hoja_espectrogramas(a.qc, a.hoja)
        print("hoja:", a.hoja)
    if a.json:
        with open(a.json, "w", encoding="utf-8") as f:
            json.dump(informe, f, ensure_ascii=False, indent=1)
        print("informe:", a.json)
    print("QC:", "TODO VERDE" if todo_ok else "HAY ROJOS")
    return 0 if todo_ok else 1


if __name__ == "__main__":
    sys.exit(_main(sys.argv[1:]))
