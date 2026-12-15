#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""gen_sonidos_dodecaedro_v6230.py — LOS CINCO SONIDOS DEL DODECAEDRO SOLAR.

LA CARTA (v6.230): la forma nueva del sol. Cada momento del Dodecaedro Solar
tiene su sonido de la casa, sintetizado aquí con numpy y guardado como .wav
PCM de 16 bits a 44 100 Hz (mono, como los de vanilla):

  · DodecaedroSolar_Uso      — el gong del sol al lanzarlo (parciales de
                               campana graves) y su destello agudo.
  · DodecaedroSolar_Golpe    — la campana de oro del roce.
  · DodecaedroSolar_Cierre   — las doce ventanas cerrándose: pestillos que
                               descienden y el tope final.
  · DodecaedroSolar_Enciende — el sol creciendo: el zumbido cálido sube.
  · DodecaedroSolar_Estalla  — el estallido: el gong grande, el bofetón de
                               aire y la lluvia de campanas de oro.

Todo se escribe en Content/Sounds/ y el banco del arnés comprueba que los
cinco existen y no están vacíos.
"""

import wave

import numpy as np

SR = 44100          # la frecuencia de muestreo de siempre
CARPETA = "AethonMod/Content/Sounds"


# ── LAS HERRAMIENTAS DE LA CASA ────────────────────────────────────────────
def t(duracion):
    return np.arange(int(SR * duracion)) / SR


def seno(f, tiempo, barrido=0.0):
    """Una sinusoide (Hz contra segundos), con barrido opcional hacia arriba."""
    fase = 2 * np.pi * (f * tiempo + 0.5 * barrido * tiempo * tiempo)
    return np.sin(fase)


def ruido(n):
    return np.random.default_rng(6230).uniform(-1, 1, n)


def pasa_bajos(x, alpha):
    y = np.empty_like(x)
    acu = 0.0
    for i, v in enumerate(x):
        acu += alpha * (v - acu)
        y[i] = acu
    return y


def envolvente(tiempo, ataque, caida):
    a = np.clip(tiempo / max(ataque, 1e-4), 0, 1)
    return a * np.exp(-np.maximum(0, tiempo) / max(caida, 1e-4))


def cola(x, fundido=0.01):
    n = min(len(x), int(SR * fundido))
    if n:
        x[-n:] *= np.linspace(1, 0, n)
    return x


def mezclar_en(x, momento, tramo):
    i = int(momento * SR)
    x[i:i + len(tramo)] += tramo[:max(0, len(x) - i)]
    return x


def escribir(nombre, x, ganancia=0.88):
    x = np.asarray(x, dtype=np.float64)
    x = x / max(1e-9, np.max(np.abs(x))) * ganancia   # normalizado, sin clips
    muestras = (x * 32767).astype("<i2")
    with wave.open(f"{CARPETA}/{nombre}.wav", "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes(muestras.tobytes())
    print(f"[gen] {CARPETA}/{nombre}.wav · {len(muestras) / SR:.2f} s · {len(muestras) * 2} B")


def gong(f0, duracion, brillo=0.5):
    """UN GONG DE LA CASA: parciales inarmónicos de campana (1, 2, 2,98,
    4,15, 5,42), cada uno con su caída propia — los agudos mueren antes."""
    tramo = t(duracion)
    parciales = [(1.0, 1.0, 0.9), (2.0, 0.55, 0.55), (2.98, 0.38, 0.34),
                 (4.15, 0.24 * brillo, 0.22), (5.42, 0.14 * brillo, 0.15)]
    x = np.zeros(len(tramo))
    for proporcion, fuerza, caida in parciales:
        x += fuerza * seno(f0 * proporcion, tramo) * envolvente(tramo, 0.006, caida * duracion / 1.5)
    return x


# ── EL USO: el gong del sol y su destello ──────────────────────────────────
def uso():
    a = 0.8
    x = np.zeros(int(SR * a))
    mezclar_en(x, 0.0, gong(196, a - 0.02))                  # el gong: SOL 3
    tramo = t(a - 0.1)
    destello = (seno(2637, tramo) * envolvente(tramo, 0.002, 0.12)
                + 0.6 * seno(3520, tramo) * envolvente(tramo, 0.002, 0.07))
    mezclar_en(x, 0.1, destello)
    aire = pasa_bajos(ruido(len(x)), 0.2) * envolvente(t(a), 0.02, 0.25) * 0.2
    escribir("DodecaedroSolar_Uso", cola(x + aire, 0.04))


# ── EL GOLPE: la campana de oro ────────────────────────────────────────────
def golpe():
    a = 0.35
    tramo = t(a)
    x = gong(1319, a, brillo=1.0) * 0.8                       # el gong agudo: MI 6
    chasquido = ruido(len(x)) * envolvente(tramo, 0.0005, 0.003) * 0.45
    escribir("DodecaedroSolar_Golpe", cola(x + chasquido, 0.03))


# ── EL CIERRE: los pestillos que descienden ────────────────────────────────
def cierre():
    a = 0.65
    x = np.zeros(int(SR * a))
    momentos = [0.0, 0.1, 0.19, 0.27, 0.34, 0.40]
    for n, momento in enumerate(momentos):
        tramo = t(a - momento)
        frec = 1500 - n * 150                       # cada pestillo, más grave
        golpe = (seno(frec, tramo) + 0.35 * seno(frec * 1.5, tramo)) * envolvente(tramo, 0.0015, 0.028)
        mezclar_en(x, momento, golpe)
    # el aire de las ventanas viniendo
    aire = pasa_bajos(ruido(len(x)), 0.18) * envolvente(t(a), 0.35, 0.16) * 0.28
    # EL TOPE: el conjunto ya cerrado
    tramo = t(a - 0.44)
    mezclar_en(x, 0.44, seno(96, tramo) * envolvente(tramo, 0.003, 0.09))
    escribir("DodecaedroSolar_Cierre", cola(x + aire, 0.03))


# ── EL ENCENDIDO: el zumbido cálido sube ────────────────────────────────────
def enciende():
    a = 0.85
    tramo = t(a)
    hinchazon = seno(44, tramo, barrido=18) * envolvente(tramo, 0.55, 0.35)
    zumbido = (seno(220, tramo, barrido=130) * 0.5 + seno(330, tramo, barrido=200) * 0.2)
    zumbido *= envolvente(tramo, 0.4, 0.45)
    n = ruido(len(tramo))
    apertura = tramo / a
    aire = (pasa_bajos(n, 0.05) * (1 - apertura) + pasa_bajos(n, 0.35) * apertura)
    aire *= envolvente(tramo, 0.5, 0.32) * 0.4
    escribir("DodecaedroSolar_Enciende", cola(hinchazon * 0.9 + zumbido + aire, 0.05))


# ── EL ESTALLIDO: el gong grande y la lluvia de campanas ───────────────────
def estalla():
    a = 1.7
    tramo = t(a)
    bombo = seno(38, tramo) * envolvente(tramo, 0.005, 0.5)
    gongazo = gong(65, a, brillo=0.8) * envolvente(tramo, 0.01, 0.8)
    n = ruido(len(tramo))
    apagon = np.exp(-tramo * 2.5)
    bofeton = (pasa_bajos(n, 0.4) * apagon + pasa_bajos(n, 0.02) * (1 - apagon)) * envolvente(tramo, 0.002, 0.55)
    # LA LLUVIA DE CAMPANAS: el oro esparciéndose tras el estallido
    lluvia = np.zeros(len(tramo))
    rng = np.random.default_rng(230)
    for _ in range(10):
        momento = rng.uniform(0.1, 1.1)
        tramo2 = t(a - momento)
        nota = gong(rng.uniform(1100, 2400), min(0.45, a - momento), brillo=1.0)
        lluvia = mezclar_en(lluvia, momento, nota * 0.25)
    escribir("DodecaedroSolar_Estalla",
             cola(bombo * 0.9 + gongazo * 0.8 + bofeton * 0.75 + lluvia, 0.06))


if __name__ == "__main__":
    uso()
    golpe()
    cierre()
    enciende()
    estalla()
