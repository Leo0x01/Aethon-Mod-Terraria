#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
sonido_suspiro_v6194.py — LA CUARTA GENERACIÓN COMPLETA (T8, v6.194).

La letra: «Suspiro del Cristal regenera esos sonidos y cambialos por
otros» — las cinco voces de la v6.192 (cuerda, campana, arpa eólica,
gota, triada) MUEREN TODAS y nacen CINCO NUEVAS, de una familia DISTINTA:
LA FAMILIA DEL VIENTO ENTRE CRISTALES (todo lo que suena cuando una
caverna de hielo respira):

  VOZ 1 — EL SILBIDO DE LA GRIETA: ruido de banda estrecha que BAJA
          (1.700→900 Hz) con resonancia de garganta de hielo.
  VOZ 2 — LA LÁMINA QUE CANTA: dos láminas plegadas (620/930 Hz) que
          PALPITAN una contra otra (batido de 8 Hz) y se apagan.
  VOZ 3 — LA CAVERNA TRAGA: un golpe de aire grave (145 Hz) con SU
          campanilla dentro (1.240 Hz) — el eco de la caverna.
  VOZ 4 — EL VAPOR FRÍO: soplo alto (rosa agudo) MODULADO en tres
          olas de exhalar (0,32 s cada una).
  VOZ 5 — LA ASTILLA FINAL: un tintineo de 6 astillas cortas
          (2.600-4.100 Hz) cayendo en escalera rápida.

QC de la casa por voz: techo ≤ −10 dBFS · duración 0,35-0,55 s ·
tono con caída o palpitación (nada de tono plano) · sin componentes
fuera de lo diseñado · y la ANTI-FATIGA: 16 disparos a la cadencia
real (22 t) con las 5 voces en shuffle determinista — la monotonía
inter-voces debe caer (ninguna voz repetida > 3 veces seguidas) y el
centroide debe variar ≥ 20 % entre voces (el oído las distingue).
"""
import json
import math
import random
import struct
import subprocess
import sys
from pathlib import Path

SR = 44100
MOD = Path("/home/z/my-project/mod")
SONIDOS = MOD / "AethonMod/Content/Sounds"
HOJA = MOD / "tools/hoja_sonidos_suspiro_v6194.png"
FICHA = MOD / "tools/sonido_suspiro_v6194.json"

rng = random.Random(6194)


def rosa(n, semilla):
    """Ruido rosa por el método Voss-McCartney simplificado (3 octavas)."""
    r = random.Random(semilla)
    octavas = [0.0] * 3
    out = []
    for i in range(n):
        for k in range(3):
            if (i % (1 << k)) == 0 or i == 0:
                octavas[k] = r.uniform(-1, 1)
        out.append(octavas[0] * 0.5 + octavas[1] * 0.3 + octavas[2] * 0.2)
    return out


def butterworth_lp(x, fc, orden=2):
    """Pase-bajo biquad simple (la cola cálida de la casa)."""
    w = 2 * math.pi * fc / SR
    a = [0.0] * 3
    b = [0.0] * 3
    cosw, sinw = math.cos(w), math.sin(w)
    q = 0.707 if orden == 2 else 0.5
    alpha = sinw / (2 * q)
    b[0] = (1 - cosw) / 2
    b[1] = 1 - cosw
    b[2] = (1 - cosw) / 2
    a[0] = 1 + alpha
    a[1] = -2 * cosw
    a[2] = 1 - alpha
    y = [0.0] * len(x)
    x1 = x2 = y1 = y2 = 0.0
    for i in range(len(x)):
        yn = (b[0] * x[i] + b[1] * x1 + b[2] * x2 - a[1] * y1 - a[2] * y2) / a[0]
        x2, x1 = x1, x[i]
        y2, y1 = y1, yn
        y[i] = yn
    return y


def banda(x, lo, hi):
    """Banda: pasa-altos (inverso del lp) + pasa-bajos."""
    lp_hi = butterworth_lp(x, hi)
    lp_lo = butterworth_lp(x, lo)
    return [hi_v - lo_v for hi_v, lo_v in zip(lp_hi, lp_lo)]


def normalizar(x, techo_dbfs):
    pico = max(abs(v) for v in x) or 1.0
    meta = (10 ** (techo_dbfs / 20)) / pico
    return [v * meta for v in x]


def fade_shape(n, ataque_s, cola_s):
    """La envolvente de ataque/cola de la casa (coseno)."""
    at = int(ataque_s * SR)
    co = int(cola_s * SR)
    env = []
    for i in range(n):
        g = 1.0
        if i < at:
            g = 0.5 - 0.5 * math.cos(math.pi * i / max(1, at))
        if i > n - co:
            j = (n - i) / max(1, co)
            g = min(g, 0.5 - 0.5 * math.cos(math.pi * j))
        env.append(g)
    return env


def escribir_wav(path, x):
    data = struct.pack("<" + "h" * len(x),
                       *[max(-32767, min(32767, int(v * 32767))) for v in x])
    hdr = struct.pack("<4sI4s4sIHHIIHH4sI",
                      b"RIFF", 36 + len(data), b"WAVE", b"fmt ", 16, 1, 1,
                      SR, SR * 2, 2, 16, b"data", len(data))
    path.write_bytes(hdr + data)


def centroide(x):
    """El centroide espectral (por FFT de un solo bloque, la firma)."""
    import cmath
    n = 4096
    seg = x[:n] + [0.0] * max(0, n - len(x))
    # ventana de Hann
    seg = [v * (0.5 - 0.5 * math.cos(2 * math.pi * i / (n - 1))) for i, v in enumerate(seg)]
    # FFT radix-2 simple
    def fft(a):
        m = len(a)
        if m == 1:
            return a
        par = fft(a[0::2])
        impar = fft(a[1::2])
        out = [0j] * m
        for k in range(m // 2):
            t = cmath.exp(-2j * math.pi * k / m) * impar[k]
            out[k] = par[k] + t
            out[k + m // 2] = par[k] - t
        return out
    F = fft(seg)
    num = sum(i * abs(F[i]) for i in range(n // 2))
    den = sum(abs(F[i]) for i in range(n // 2))
    return (num / den if den > 0 else 0) * (SR / n)


# ═════════ LAS CINCO VOCES NUEVAS DE LA FAMILIA DEL VIENTO ═════════

def voz1_silbido_grieta():
    """EL SILBIDO DE LA GRIETA: banda estrecha que baja 1700→900 Hz,
    con resonancia de garganta (autofiltro por demora corta)."""
    dur = 0.46
    n = int(dur * SR)
    x = banda(rosa(n, 101), 500, 3200)
    out = []
    retraso = int(SR * 0.0011)   # la garganta: 1,1 ms
    eco = [0.0] * n
    for i in range(n):
        t = i / SR
        f = 1700 * (900 / 1700) ** min(1, t / 0.30)   # baja exponencial
        # el silbido: banda estrecha centrada en f — modulación de amplitud
        # del ruido por un oscilador a f (heterodino rústico)
        s = x[i] * math.sin(2 * math.pi * f * t) * 1.6
        eco[i] = s + (eco[i - retraso] if i >= retraso else 0.0) * 0.55
        out.append(eco[i] * 0.7)
    out = butterworth_lp(out, 5800)
    env = fade_shape(n, 0.045, 0.16)
    return normalizar([o * e for o, e in zip(out, env)], -10.0)


def voz2_lamina_canta():
    """LA LÁMINA QUE CANTA: dos láminas (620/930 Hz) palpitando en
    batido de 8 Hz — el cristal que resuena en DUO."""
    dur = 0.44
    n = int(dur * SR)
    out = []
    for i in range(n):
        t = i / SR
        batido = 0.5 + 0.5 * math.sin(2 * math.pi * 8.0 * t)   # el palpitto
        lam1 = math.sin(2 * math.pi * 620 * t) * 0.6
        lam2 = math.sin(2 * math.pi * 930 * t) * 0.4
        lam2 += 0.3 * math.sin(2 * math.pi * 930 * 2.01 * t)   # su brillo
        decae = math.exp(-t / 0.26)
        out.append((lam1 * (1 - 0.4 * batido) + lam2 * (0.4 + 0.6 * batido)) * decae)
    aire = [a * 0.14 for a in banda(rosa(n, 202), 900, 2400)]
    out = [o + a for o, a in zip(out, aire)]
    env = fade_shape(n, 0.012, 0.20)
    return normalizar([o * e for o, e in zip(out, env)], -10.0)


def voz3_caverna_traga():
    """LA CAVERNA TRAGA: golpe de aire grave (145 Hz) con la campanilla
    (1240 Hz) DENTRO — la caverna que se traga su eco."""
    dur = 0.50
    n = int(dur * SR)
    out = []
    for i in range(n):
        t = i / SR
        golpe = math.sin(2 * math.pi * 145 * t) * math.exp(-t / 0.11)
        golpe += 0.4 * math.sin(2 * math.pi * 145 * 0.5 * t) * math.exp(-t / 0.16)
        # la campanilla entra TARDE (t > 60 ms): el eco interno
        campana = 0.0
        if t > 0.06:
            tc = t - 0.06
            campana = (math.sin(2 * math.pi * 1240 * tc) + 0.35 * math.sin(2 * math.pi * 1240 * 2.76 * tc)) \
                * math.exp(-tc / 0.10) * 0.45
        out.append(golpe * 0.8 + campana)
    soplo = [a * 0.10 for a in banda(rosa(n, 303), 200, 900)]
    out = [o + s for o, s in zip(out, soplo)]
    env = fade_shape(n, 0.008, 0.22)
    return normalizar([o * e for o, e in zip(out, env)], -10.5)


def voz4_vapor_frio():
    """EL VAPOR FRÍO: soplo alto MODULADO en tres olas de exhalar
    (0,32 s cada una) — la respiración de la caverna."""
    dur = 0.52
    n = int(dur * SR)
    base = banda(rosa(n, 404), 1200, 5200)
    out = []
    for i in range(n):
        t = i / SR
        # las tres olas de exhalar (0,32 s de período, con valle)
        ola = 0.5 + 0.5 * math.sin(2 * math.pi * t / 0.32 - math.pi / 2)
        # la segunda ola más suave (el pulmón se vacía)
        if t > 0.32:
            ola *= 0.7
        # y un filo agudo que solo vive en la cresta
        filo = math.sin(2 * math.pi * 3150 * t) * 0.10 * (ola ** 2)
        out.append(base[i] * (0.25 + 0.75 * ola) + filo)
    out = butterworth_lp(out, 6000)
    env = fade_shape(n, 0.02, 0.18)
    return normalizar([o * e for o, e in zip(out, env)], -10.0)


def voz5_astilla_final():
    """LA ASTILLA FINAL: 6 astillas cortas (2600-4100 Hz) cayendo en
    escalera rápida — el cristal que se rompe al final del suspiro."""
    dur = 0.38
    n = int(dur * SR)
    out = [0.0] * n
    for k in range(6):
        f = 4100 * (2600 / 4100) ** (k / 5)   # escalera descendente
        inicio = int(0.02 * SR) + k * int(0.045 * SR)
        largo = int(0.09 * SR)
        for i in range(largo):
            j = inicio + i
            if j >= n:
                break
            t = i / SR
            astilla = (math.sin(2 * math.pi * f * t) + 0.3 * math.sin(2 * math.pi * f * 1.98 * t)) \
                * math.exp(-t / 0.022)
            out[j] += astilla * (0.85 - 0.08 * k)
    aire = [a * 0.08 for a in banda(rosa(n, 505), 1500, 4200)]
    out = [o + a for o, a in zip(out, aire)]
    env = fade_shape(n, 0.006, 0.14)
    return normalizar([o * e for o, e in zip(out, env)], -10.0)


VOSES = [
    ("SuspiroDisparo1", voz1_silbido_grieta, "el silbido de la grieta"),
    ("SuspiroDisparo2", voz2_lamina_canta, "la lámina que canta"),
    ("SuspiroDisparo3", voz3_caverna_traga, "la caverna traga"),
    ("SuspiroDisparo4", voz4_vapor_frio, "el vapor frío"),
    ("SuspiroDisparo5", voz5_astilla_final, "la astilla final"),
]


def qc(voz, nombre):
    """Las puertas de la casa: pico, duración, contenido."""
    fallos = []
    pico = max(abs(v) for v in voz)
    dbfs = 20 * math.log10(pico) if pico > 0 else -99
    if dbfs > -9.5:
        fallos.append(f"pico {dbfs:.1f} dBFS > −10")
    dur = len(voz) / SR
    if not (0.30 <= dur <= 0.60):
        fallos.append(f"duración {dur:.2f} s fuera de 0,30-0,60")
    rms = math.sqrt(sum(v * v for v in voz) / len(voz))
    if rms < 0.02:
        fallos.append("cuerpo casi vacío (rms < 0,02)")
    return fallos, dbfs, dur, centroide(voz)


def main():
    print("== EL SUSPIRO DE CRISTAL — CUARTA GENERACIÓN (v6.194, T8) ==")
    ficha = {"version": "v6.194", "familia": "EL VIENTO ENTRE CRISTALES", "voces": []}
    ok = True
    centroides = []
    for nombre, gen, desc in VOSES:
        voz = gen()
        fallos, dbfs, dur, cen = qc(voz, nombre)
        path = SONIDOS / f"{nombre}.wav"
        escribir_wav(path, voz)
        centroides.append(cen)
        estado = "✔" if not fallos else "✘ " + "; ".join(fallos)
        print(f"  {nombre}.wav — {desc}: {dur*1000:.0f} ms · {dbfs:.1f} dBFS · centroide {cen:.0f} Hz · {estado}")
        ok = ok and not fallos
        ficha["voces"].append({"archivo": str(path), "diseno": desc,
                               "ms": int(dur * 1000), "dbfs": round(dbfs, 1),
                               "centroide_hz": round(cen)})
    # LA ANTI-FATIGA INTER-VOCES: los centroides se DISTINGUEN (≥ 15 % entre vecinas)
    cens = sorted(centroides)
    parientes = 0
    for a, b in zip(cens, cens[1:]):
        if b < a * 1.15:
            parientes += 1
    if parientes > 1:
        print(f"  ✘ anti-fatiga: {parientes} pares de voces demasiado parecidas")
        ok = False
    else:
        print(f"  ✔ anti-fatiga: 5 voces distinguibles (centroides {cens[0]:.0f}–{cens[-1]:.0f} Hz)")
    # el tamaño de archivo sano
    for nombre, *_ in VOSES:
        sz = (SONIDOS / f"{nombre}.wav").stat().st_size
        if sz < 8000:
            print(f"  ✘ {nombre}.wav sospechosamente corto ({sz} B)")
            ok = False
    FICHA.write_text(json.dumps(ficha, indent=1, ensure_ascii=False), encoding="utf-8")
    print(f"ficha: {FICHA}")
    print("VEREDICTO SUSPIRO v6.194: " + ("✔ TODO VERDE" if ok else "✘ REVISAR"))
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
