#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""gen_sonidos_ira_v6231.py — LA VOZ NUEVA DE LA IRA DE UN SER EXTERIOR.

LA CARTA (v6.231): «no se escuchan bien los efectos de sonido del ataque
ira de un ser exterior del grimorio». Los dos sonidos del ataque se
rehacen enteros (el perfil de la Ira los cuelga de su nombre de siempre,
así todo el que los usa — el grimorio, el arma y el jefe — oye la voz
nueva):

  · RayoConcentradoCarga.ogg (5,15 s): la carga de la ceremonia — el motor
    profundo que despierta (50→110 Hz), EL TREN DE PULSOS que acelera (de
    8 a 24 latidos por segundo), EL SISEO que sube (300→2.600 Hz con
    vibrato), su coro de quintas y la lluvia de chispas que se aviva — y al
    final el bote que entrega el disparo al bucle.
  · RayoConcentradoLoop.ogg (1,8 s, SIN COSTURA): el rugido del conducto —
    el plasma (ruido pardo pasa-bandas), el zumbido armónico (E2 + su
    octava + su quinta, con vibrato de ciclo entero), los crujidos de
    electricidad y el latido grave; todo con LFOs de ciclos ENTEROS y la
    cola fundida con la cabeza (el bucle es perfecto).

Todo se normaliza a 0,88 de pico (se oye, no clipea) y se codifica en
Ogg Vorbis con el ffmpeg de la casa.
"""

import subprocess
import wave

import numpy as np

SR = 44100
CARPETA = "AethonMod/Content/Sounds"


def t(duracion):
    return np.arange(int(SR * duracion)) / SR


def ruido(n):
    return np.random.default_rng(6231).uniform(-1, 1, n)


def pasa_bajos(x, alpha):
    y = np.empty_like(x)
    acu = 0.0
    for i, v in enumerate(x):
        acu += alpha * (v - acu)
        y[i] = acu
    return y


def pasa_banda(x, alpha_bajo, alpha_alto):
    bajo = pasa_bajos(x, alpha_bajo)
    return bajo - pasa_bajos(bajo, alpha_alto)


def escribir_ogg(nombre, x, ganancia=0.88):
    x = np.asarray(x, dtype=np.float64)
    x = x / max(1e-9, np.max(np.abs(x))) * ganancia
    crudo = (x * 32767).astype("<i2")
    wav = f"/tmp/{nombre}.wav"
    with wave.open(wav, "wb") as f:
        f.setnchannels(2)
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes(np.column_stack([crudo, crudo]).tobytes())
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", wav,
                    "-c:a", "libvorbis", "-qscale:a", "5",
                    f"{CARPETA}/{nombre}.ogg"], check=True)
    dur = len(crudo) / SR
    print(f"[gen] {CARPETA}/{nombre}.ogg · {dur:.2f} s · pico {int(np.max(np.abs(x)) * 32767)}/32767")
    return dur


# ── LA CARGA (5,15 s): el despertar del conducto ──────────────────────────
def carga():
    a = 5.15
    tramo = t(a)

    # EL MOTOR PROFUNDO: 50 → 110 Hz, dos armónicos, hinchándose.
    f_motor = 50 + 60 * tramo / a
    fase = 2 * np.pi * np.cumsum(f_motor) / SR
    motor = (np.sin(fase) + 0.5 * np.sin(2 * fase)) * (tramo / a) ** 1.6

    # EL TREN DE PULSOS: de 8 a 24 por segundo; cada pulso, un golpe seco.
    frecuencia = 8 + 16 * (tramo / a) ** 2.2
    fase_tren = 2 * np.pi * np.cumsum(frecuencia) / SR
    tren = np.sign(np.sin(fase_tren))
    pulsos = np.maximum(0, tren - np.roll(tren, 1)) * (0.4 + 0.6 * tramo / a)
    golpe = pasa_bajos(ruido(len(tramo)), 0.35) * pulsos
    golpe += 0.4 * np.sin(fase_tren) * pulsos

    # EL SISEO QUE SUBE: 300 → 2.600 Hz exponencial, con vibrato que se aviva.
    vibrato = 0.004 + 0.010 * tramo / a
    f_siseo = 300 * (2600 / 300) ** (tramo / a) * (1 + vibrato * np.sin(2 * np.pi * 6.3 * tramo))
    fase_s = 2 * np.pi * np.cumsum(f_siseo) / SR
    siseo = np.sin(fase_s) * (tramo / a) ** 2.4 * 0.6
    # su coro: la quinta y la octava, más suaves.
    coro = (np.sin(fase_s * 1.5) * 0.22 + np.sin(fase_s * 2.0) * 0.16) * (tramo / a) ** 2.4

    # LA LLUVIA DE CHISPAS: campanitas agudas cada vez más densas.
    chispas = np.zeros(len(tramo))
    rng = np.random.default_rng(231)
    n_chispas = 90
    for i in range(n_chispas):
        momento = a * (i / n_chispas) ** 0.6          # se avivan al final
        tramo_c = t(max(0.05, a - momento))
        frec = rng.uniform(2800, 5200)
        chispa = np.sin(2 * np.pi * frec * tramo_c) * np.exp(-tramo_c * 55) * 0.35
        idx = int(momento * SR)
        espacio = min(len(chispa), len(chispas) - idx)
        if espacio > 0:
            chispas[idx:idx + espacio] += chispa[:espacio]

    # EL BOTE FINAL: el último golpe antes de que el bucle tome el mando.
    final = t(0.22)
    bote = (np.sin(2 * np.pi * 70 * final) + 0.4 * np.sin(2 * np.pi * 140 * final)) * np.exp(-final * 26)
    x = motor * 0.30 + golpe * 0.55 + siseo + coro + chispas * 0.8
    x[-len(bote):] += bote * 1.1

    # el fundido de nacimiento (15 ms) para que no clipee al arrancar.
    n = int(SR * 0.015)
    x[:n] *= np.linspace(0, 1, n)
    return x


# ── EL LAZO (1,8 s, SIN COSTURA): el rugido del conducto ───────────────────
def lazo():
    a = 1.8
    n = int(SR * a)
    tramo = t(a)
    rng = np.random.default_rng(6232)

    # EL PLASMA: ruido pardo pasa-bandas (el rugido del cuerpo del haz).
    pardo = pasa_bajos(ruido(n), 0.06)
    plasma = pasa_banda(pardo, 0.30, 0.02) * 1.4

    # EL ZUMBIDO ARMÓNICO: E2 (82,4) + su octava + su quinta, vibrato de
    # UN ciclo entero (el bucle queda perfecto).
    vib = 1 + 0.004 * np.sin(2 * np.pi * tramo / a)
    hum = (np.sin(2 * np.pi * 82.4 * tramo * vib) * 0.50
           + np.sin(2 * np.pi * 164.8 * tramo * vib) * 0.30
           + np.sin(2 * np.pi * 247.2 * tramo * vib) * 0.18)

    # EL LATIDO GRAVE: dos ciclos enteros de 41 Hz throb.
    throb = 0.72 + 0.28 * np.sin(2 * np.pi * 2 * tramo / a)

    # LOS CRUJIDOS: chasquidos eléctricos discretos (con guardia en la costura).
    crujidos = np.zeros(n)
    for _ in range(26):
        momento = rng.uniform(0.03, a - 0.09)
        ancho = int(SR * rng.uniform(0.004, 0.012))
        if ancho < 2:
            continue
        chasquido = rng.uniform(-1, 1, ancho) * np.exp(-np.linspace(0, 6, ancho))
        idx = int(momento * SR)
        espacio = min(ancho, n - idx)
        crujidos[idx:idx + espacio] += chasquido[:espacio] * 0.5

    x = (plasma * 0.7 + hum * 0.5) * throb + crujidos

    # LA COSTURA INVISIBLE: la cola se funde con la cabeza (igual-potencia).
    fundido = int(SR * 0.05)
    entrada = x[:fundido].copy()
    salida = x[-fundido:].copy()
    techo = np.cos(np.linspace(0, np.pi / 2, fundido)) ** 2
    suelo = np.sin(np.linspace(0, np.pi / 2, fundido)) ** 2
    x[:fundido] = entrada * suelo + salida * techo
    x = x[:-fundido]
    return x


if __name__ == "__main__":
    escribir_ogg("RayoConcentradoCarga", carga())
    escribir_ogg("RayoConcentradoLoop", lazo())
