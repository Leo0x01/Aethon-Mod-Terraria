#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""gen_sonidos_metronomo_v6229.py — LOS CINCO SONIDOS DEL METRÓNOMO TARDÍO.

LA CARTA (v6.229): «intenta mejorar el proyectil usando tantos recursos
como puedas y crea efectos de sonido para el proyectil». Hasta la v6.228
el arma sonaba con el Item122 de vanilla (el rayo de siempre) en sus
cuatro momentos; ahora cada momento tiene su sonido DE LA CASA,
sintetizado aquí con numpy y guardado como .wav PCM de 16 bits a 44 100 Hz
(mono, como los de vanilla):

  · MetronomoTardio_Uso      — el tictac del reloj que lanza el cubo, con
                               su campana (el uso del arma).
  · MetronomoTardio_Golpe    — la campanita de cristal del golpe de roce.
  · MetronomoTardio_Cierre   — las caras cerrándose: chasquidos metálicos
                               que aceleran y el pestillo al final.
  · MetronomoTardio_Enciende — el sol encendién­dose: un grave que crece y
                               un barrido de luz hacia arriba.
  · MetronomoTardio_Estalla  — el estallido: el trueno grave, el bofetón
                               de aire y la lluvia de campanitas de las
                               runas apagándose.

Todo se escribe en Content/Sounds/ y el arnés comprueba en su banco que
los cinco existen y no están vacíos.
"""

import struct
import wave

import numpy as np

SR = 44100          # la frecuencia de muestreo de siempre
CARPETA = "AethonMod/Content/Sounds"


# ── LAS HERRAMIENTAS DE LA CASA ────────────────────────────────────────────
def t(duracion):
    return np.arange(int(SR * duracion)) / SR


def seno(f, tiempo, profundo=0.0):
    """Una sinusoide (Hz contra segundos), con vibrato opcional."""
    fase = 2 * np.pi * (f * tiempo + profundo * np.sin(2 * np.pi * 5.5 * tiempo) * tiempo)
    return np.sin(fase)


def ruido(n):
    return np.random.default_rng(6229).uniform(-1, 1, n)


def pasa_bajos(x, alpha):
    """Un filtro de un polo: alpha 1 = sin filtrar, alpha 0 = mudo."""
    y = np.empty_like(x)
    acu = 0.0
    for i, v in enumerate(x):
        acu += alpha * (v - acu)
        y[i] = acu
    return y


def envolvente(tiempo, ataque, caida):
    """Ataque lineal y caída exponencial (en segundos)."""
    a = np.clip(tiempo / max(ataque, 1e-4), 0, 1)
    return a * np.exp(-np.maximum(0, tiempo) / max(caida, 1e-4))


def cola(x, fundido=0.01):
    """El borde final a cero (sin chasquido de corte)."""
    n = min(len(x), int(SR * fundido))
    if n:
        x[-n:] *= np.linspace(1, 0, n)
    return x


def mezclar_en(x, momento, tramo):
    """Suma «tramo» dentro de «x» empezando en el segundo «momento»,
    recortando por el final si sobra (los redondeos no importan)."""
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


# ── EL USO: tictac y campana ───────────────────────────────────────────────
def uso():
    a = 0.62
    x = np.zeros(int(SR * a))
    for momento, frec, tono in [(0.0, 1900, 0.028), (0.11, 1350, 0.045)]:
        tramo = t(a - momento)
        golpe = seno(frec, tramo) * envolvente(tramo, 0.002, tono)
        golpe += 0.35 * seno(frec * 2.4, tramo) * envolvente(tramo, 0.001, 0.012)
        mezclar_en(x, momento, golpe)
    # LA CAMPANA: dos parciales de cristal que suenan al lanzar el cubo
    tramo = t(a - 0.05)
    campana = (seno(1568, tramo) * envolvente(tramo, 0.004, 0.30)
               + 0.45 * seno(2349, tramo) * envolvente(tramo, 0.003, 0.16)
               + 0.22 * seno(3136, tramo) * envolvente(tramo, 0.002, 0.09))
    mezclar_en(x, 0.05, campana)
    # el aire del lanzamiento
    aire = pasa_bajos(ruido(len(x)), 0.12) * envolvente(t(a), 0.01, 0.18) * 0.25
    escribir("MetronomoTardio_Uso", cola(x + aire, 0.03))


# ── EL GOLPE: la campanita de cristal del roce ─────────────────────────────
def golpe():
    a = 0.4
    tramo = t(a)
    x = (seno(2093, tramo) * envolvente(tramo, 0.002, 0.16)
         + 0.6 * seno(2637, tramo) * envolvente(tramo, 0.002, 0.11)
         + 0.3 * seno(3520, tramo) * envolvente(tramo, 0.001, 0.06))
    chasquido = ruido(len(x)) * envolvente(tramo, 0.0005, 0.004) * 0.5
    escribir("MetronomoTardio_Golpe", cola(x + chasquido, 0.03))


# ── EL CIERRE: chasquidos que aceleran y el pestillo ───────────────────────
def cierre():
    a = 0.6
    x = np.zeros(int(SR * a))
    momentos = [0.0, 0.12, 0.22, 0.30, 0.36, 0.40]
    for n, momento in enumerate(momentos):
        tramo = t(a - momento)
        frec = 850 + n * 190                       # cada chasquido más agudo
        golpe = (seno(frec, tramo) + 0.4 * seno(frec * 2.7, tramo)) * envolvente(tramo, 0.0015, 0.03)
        mezclar_en(x, momento, golpe)
    # la carrera que acelera (el aire entre chasquido y chasquido)
    correr = pasa_bajos(ruido(len(x)), 0.25) * envolvente(t(a), 0.28, 0.14) * 0.3
    # EL PESTILLO: el golpe grave del cubo ya cerrado
    tramo = t(a - 0.44)
    pestillo = seno(140, tramo) * envolvente(tramo, 0.002, 0.07)
    mezclar_en(x, 0.44, pestillo)
    escribir("MetronomoTardio_Cierre", cola(x + correr, 0.03))


# ── EL ENCENDIDO: el grave que crece y la luz hacia arriba ─────────────────
def enciende():
    a = 0.8
    tramo = t(a)
    hinchazon = seno(52 + 14 * tramo / a, tramo) * envolvente(tramo, 0.5, 0.32)
    luz = seno(300 + 800 * (tramo / a) ** 2, tramo, profundo=0.25) * envolvente(tramo, 0.4, 0.4)
    # EL AIRE QUE SE ABRE: el filtro oscuro y el claro cruzados (el brillo
    # entra conforme el sol se enciende)
    n = ruido(len(tramo))
    apertura = tramo / a
    aire = (pasa_bajos(n, 0.04) * (1 - apertura) + pasa_bajos(n, 0.3) * apertura)
    aire *= envolvente(tramo, 0.45, 0.3) * 0.5
    escribir("MetronomoTardio_Enciende", cola(hinchazon * 0.8 + luz * 0.5 + aire, 0.05))


# ── EL ESTALLIDO: trueno, bofetón y la lluvia de runas ─────────────────────
def estalla():
    a = 1.5
    tramo = t(a)
    trueno = seno(46, tramo) * envolvente(tramo, 0.004, 0.4)
    # EL BOFETÓN: el filtro se cierra conforme se apaga la explosión
    n = ruido(len(tramo))
    cierre_ = np.exp(-tramo * 3)
    golpe = (pasa_bajos(n, 0.3) * cierre_ + pasa_bajos(n, 0.02) * (1 - cierre_)) * envolvente(tramo, 0.002, 0.5)
    # LA LLUVIA DE CAMPANITAS: las runas apagándose después del bofetón
    lluvia = np.zeros(len(tramo))
    rng = np.random.default_rng(229)
    for _ in range(9):
        momento = rng.uniform(0.12, 0.9)
        tramo2 = t(a - momento)
        frec = rng.uniform(1800, 3600)
        nota = seno(frec, tramo2) * envolvente(tramo2, 0.002, 0.22)
        mezclar_en(lluvia, momento, nota)
    escribir("MetronomoTardio_Estalla",
             cola(trueno * 0.95 + golpe * 0.85 + lluvia * 0.3, 0.05))


if __name__ == "__main__":
    uso()
    golpe()
    cierre()
    enciende()
    estalla()
