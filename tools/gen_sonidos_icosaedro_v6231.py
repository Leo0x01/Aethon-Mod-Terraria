#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""gen_sonidos_icosaedro_v6231.py — LOS CINCO SONIDOS DEL ICOSAEDRO SOLAR.

LA CARTA (v6.231): «crea una 3ra figura geometrica esta vez un icosaedro,
el arma se llamara Icosaedro Solar, ya sabes mismo patron». Cada momento del
icosaedro tiene su voz propia de la casa — cristal y nieve estelar, distinta
del tictac del cubo y del gong del dodecaedro — sintetizada con numpy y
guardada como .wav PCM de 16 bits a 44 100 Hz (mono, como los de vanilla):

  · IcosaedroSolar_Uso      — el carillón de cristal que lo lanza.
  · IcosaedroSolar_Golpe    — la campanita de hielo del roce.
  · IcosaedroSolar_Cierre   — las veinte ventanas cerrándose: escarcha que
                              se asienta y el tope final.
  · IcosaedroSolar_Enciende — el brillo sube: el coro de cristal crece.
  · IcosaedroSolar_Estalla  — el estallido: el cristal entero revienta en
                              una lluvia de esquirlas de campana.
"""

import wave

import numpy as np

SR = 44100
CARPETA = "AethonMod/Content/Sounds"


def t(duracion):
    return np.arange(int(SR * duracion)) / SR


def seno(f, tiempo, barrido=0.0):
    fase = 2 * np.pi * (f * tiempo + 0.5 * barrido * tiempo * tiempo)
    return np.sin(fase)


def ruido(n):
    return np.random.default_rng(6231).uniform(-1, 1, n)


def pasa_bajos(x, alpha):
    y = np.empty_like(x)
    acu = 0.0
    for i, v in enumerate(x):
        acu += alpha * (v - acu)
        y[i] = acu
    return y


def cola(x, fundido=0.01):
    n = min(len(x), int(SR * fundido))
    if n:
        x[-n:] *= np.linspace(1, 0, n)
    return x


def campana(f0, duracion, brillo=0.5):
    """UNA CAMPANA DE CRISTAL: parciales inarmónicos de campana (1, 2,32,
    3,92, 5,86 — la familia fría), los agudos mueren antes."""
    tramo = t(duracion)
    parciales = [(1.0, 1.0, 1.4), (2.32, 0.5, 0.9), (3.92, 0.3, 0.55),
                 (5.86, 0.18 * brillo, 0.35)]
    x = np.zeros(len(tramo))
    for proporcion, fuerza, caida in parciales:
        x += fuerza * seno(f0 * proporcion, tramo) * np.exp(-tramo / (caida * duracion / 2.2))
    return x


def escribir(nombre, x, ganancia=0.88):
    x = np.asarray(x, dtype=np.float64)
    x = x / max(1e-9, np.max(np.abs(x))) * ganancia
    muestras = (x * 32767).astype("<i2")
    with wave.open(f"{CARPETA}/{nombre}.wav", "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes(muestras.tobytes())
    print(f"[gen] {CARPETA}/{nombre}.wav · {len(muestras) / SR:.2f} s · {len(muestras) * 2} B")


# ── EL USO: el carillón de cristal ─────────────────────────────────────────
def uso():
    a = 0.7
    x = np.zeros(int(SR * a))
    tramo = t(a)
    # tres notas del carillón subiendo (un arpegio de campana)
    for i, (f0, momento, fuerza) in enumerate([(1319, 0.0, 0.9), (1568, 0.13, 0.75), (2093, 0.26, 0.65)]):
        campanita = campana(f0, a - momento, brillo=1.0) * fuerza
        idx = int(momento * SR)
        espacio = min(len(campanita), len(x) - idx)
        if espacio > 0:
            x[idx:idx + espacio] += campanita[:espacio] * np.exp(-tramo[:espacio] * 0.4)
    bruma = pasa_bajos(ruido(len(x)), 0.25) * np.exp(-tramo * 3.5) * 0.18
    escribir("IcosaedroSolar_Uso", cola(x + bruma, 0.04))


# ── EL GOLPE: la campanita de hielo ────────────────────────────────────────
def golpe():
    a = 0.32
    tramo = t(a)
    x = campana(1760, a, brillo=1.0) * 0.85
    chasquido = ruido(len(x)) * np.exp(-tramo * 260) * 0.4
    escribir("IcosaedroSolar_Golpe", cola(x + chasquido, 0.03))


# ── EL CIERRE: la escarcha que se asienta ─────────────────────────────────
def cierre():
    a = 0.6
    x = np.zeros(int(SR * a))
    # seis escarchas que se asientan, cada una más aguda (las ventanas cierran)
    for n, momento in enumerate([0.0, 0.09, 0.17, 0.24, 0.30, 0.35]):
        tramo = t(a - momento)
        frec = 2400 - n * 220
        escarcha = (seno(frec, tramo) + 0.4 * seno(frec * 1.5, tramo)) * np.exp(-tramo * 46)
        idx = int(momento * SR)
        espacio = min(len(escarcha), len(x) - idx)
        if espacio > 0:
            x[idx:idx + espacio] += escarcha[:espacio] * 0.7
    aire = pasa_bajos(ruido(len(x)), 0.3) * np.exp(-t(a) * 3.0) * 0.22
    tramo = t(a - 0.38)
    tope = seno(110, tramo) * np.exp(-tramo * 10)
    x[38 * SR // 100:38 * SR // 100 + len(tope)] += tope
    escribir("IcosaedroSolar_Cierre", cola(x + aire, 0.03))


# ── EL ENCENDEDO: el coro de cristal crece ────────────────────────────────
def enciende():
    a = 0.8
    tramo = t(a)
    hinchazon = seno(52, tramo, barrido=26) * np.minimum(1, tramo / a)
    coro = (seno(660, tramo, barrido=420) * 0.45 + seno(990, tramo, barrido=620) * 0.25)
    coro *= np.minimum(1, tramo / (a * 0.7)) ** 2
    n = ruido(len(tramo))
    escarcha = pasa_bajos(n, 0.3) * np.minimum(tramo / a, 1) * 0.3
    escribir("IcosaedroSolar_Enciende", cola(hinchazon * 0.9 + coro + escarcha, 0.05))


# ── EL ESTALLIDO: el cristal entero revienta ───────────────────────────────
def estalla():
    a = 1.5
    tramo = t(a)
    bombo = seno(46, tramo) * np.exp(-tramo * 3.2)
    cristalazo = campana(1046, a, brillo=1.0) * np.exp(-tramo * 2.2) * 0.9
    n = ruido(len(tramo))
    apagon = np.exp(-tramo * 2.0)
    bofeton = (pasa_bajos(n, 0.5) * apagon + pasa_bajos(n, 0.03) * (1 - apagon)) * np.exp(-tramo * 1.8) * 0.8
    # LA LLUVIA DE ESQUIRLAS: campanitas de cristal esparciéndose
    lluvia = np.zeros(len(tramo))
    rng = np.random.default_rng(231)
    for _ in range(14):
        momento = rng.uniform(0.05, 1.0)
        tramo2 = t(min(0.5, a - momento))
        esquirla = campana(rng.uniform(1600, 3600), min(0.5, a - momento), brillo=1.0)
        idx = int(momento * SR)
        espacio = min(len(esquirla), len(lluvia) - idx)
        if espacio > 0:
            lluvia[idx:idx + espacio] += esquirla[:espacio] * 0.22
    escribir("IcosaedroSolar_Estalla", cola(bombo * 0.95 + cristalazo + bofeton + lluvia, 0.06))


if __name__ == "__main__":
    uso()
    golpe()
    cierre()
    enciende()
    estalla()
