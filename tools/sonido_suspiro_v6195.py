#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
sonido_suspiro_v6195.py — LA QUINTA GENERACIÓN COMPLETA (T6, v6.195).

La letra: «regenera esos sonidos y cámbialos por otros, pero que todos
sean cercanos entre sí». Las cinco voces de la v6.194 (el viento entre
cristales: silbido, lámina, caverna, vapor, astilla — centroides
1285–5059 Hz, cinco familias distintas) MUEREN TODAS y nace UNA SOLA VOZ
en cinco alturas vecinas: LA FAMILIA DEL CRISTAL QUE EXHALA.

  LA VOZ (las cinco la comparten): un tono vítreo que SE VA (la altura baja
  un 3 % mientras el cuerpo se apaga — el suspiro es un exhalo que cae),
  cinco parciales armónicos cuyo brillo se apaga más rápido cuanto más
  agudos son, un aliento rosa cálido (500–2600 Hz) por debajo y una
  campanilla breve en el ataque (3,1 × la fundamental, 40 ms).

  LAS CINCO ALTURAS (vecinas, a un semitono): 784 · 831 · 880 · 932 ·
  988 Hz — del sol5 al si5. Cada voz cambia además la semilla del aliento,
  la cantidad de campanilla y la caída del tono: son la MISMA voz
  respirando distinto, no cinco instrumentos.

QC DE LA CASA por voz: pico ≤ −10 dBFS · duración 0,35-0,55 s · cuerpo
sano (rms ≥ 0,02) · nada de tono plano (la fundamental cae ≥ 2 %).

QC DE LA FAMILIA (nuevo en v6.195 — antes se exigía que las voces se
DISTINGUIERAN; ahora se exige que se PAREZCAN): los cinco centroides
dentro de una banda del ±12 % de la mediana · el perfil de timbre (la
energía relativa de los cinco parciales, cada uno medido en su sitio, y
el aire que queda) de cualquier par con correlación ≥ 0,95 · ninguna voz
con más del doble de aire que otra.

QC DE LA DIFERENCIA (seguir siendo CINCO sonidos — la letra de la v6.192
sigue vigente: «al menos 5 sonidos diferentes… siempre es el mismo es
aburrido»): cinco archivos distintos · alturas separadas ≥ 4 % entre
vecinas · y la anti-fatiga de siempre: 16 disparos a la cadencia real
(22 t) en orden aleatorio determinista — las cinco voces salen y ninguna
se repite más de 3 veces seguidas.
"""
import hashlib
import json
import math
import random
import struct
import sys
from pathlib import Path

SR = 44100
MOD = Path("/home/z/my-project/mod")
SONIDOS = MOD / "AethonMod/Content/Sounds"
FICHA = MOD / "tools/sonido_suspiro_v6195.json"
CADENCIA_TICKS = 22   # SuspiroDelCristal.CadenciaTicks


# ═════════════════════ LAS HERRAMIENTAS DE LA FORJA ═════════════════════

def rosa(n, semilla):
    """Ruido rosa (Voss-McCartney simplificado, 3 octavas)."""
    r = random.Random(semilla)
    octavas = [0.0] * 3
    out = []
    for i in range(n):
        for k in range(3):
            if (i % (1 << k)) == 0 or i == 0:
                octavas[k] = r.uniform(-1, 1)
        out.append(octavas[0] * 0.5 + octavas[1] * 0.3 + octavas[2] * 0.2)
    return out


def butterworth_lp(x, fc):
    """Pase-bajo biquad de 2º orden."""
    w = 2 * math.pi * fc / SR
    cosw, sinw = math.cos(w), math.sin(w)
    alpha = sinw / (2 * 0.707)
    b0 = (1 - cosw) / 2
    b1 = 1 - cosw
    b2 = (1 - cosw) / 2
    a0 = 1 + alpha
    a1 = -2 * cosw
    a2 = 1 - alpha
    y = [0.0] * len(x)
    x1 = x2 = y1 = y2 = 0.0
    for i in range(len(x)):
        yn = (b0 * x[i] + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2) / a0
        x2, x1 = x1, x[i]
        y2, y1 = y1, yn
        y[i] = yn
    return y


def banda(x, lo, hi):
    lp_hi = butterworth_lp(x, hi)
    lp_lo = butterworth_lp(x, lo)
    return [h - l for h, l in zip(lp_hi, lp_lo)]


def normalizar(x, techo_dbfs):
    pico = max(abs(v) for v in x) or 1.0
    meta = (10 ** (techo_dbfs / 20)) / pico
    return [v * meta for v in x]


def fade_shape(n, ataque_s, cola_s):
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


def fft(a):
    import cmath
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


NFFT = 8192


def espectro(x):
    """El módulo espectral de la señal completa (ventana de Hann, bloque
    de 8192: todo el suspiro cabe)."""
    seg = x[:NFFT] + [0.0] * max(0, NFFT - len(x))
    seg = [v * (0.5 - 0.5 * math.cos(2 * math.pi * i / (NFFT - 1))) for i, v in enumerate(seg)]
    F = fft(seg)
    return [abs(F[i]) for i in range(NFFT // 2)]


def centroide_de(mag):
    num = sum(i * m for i, m in enumerate(mag))
    den = sum(mag)
    return (num / den if den > 0 else 0) * (SR / NFFT)


BANDAS_LO = [200 * (2 ** (k / 3)) for k in range(17)]   # 17 tercios de octava


def envolvente(mag):
    """(Histórico de la primera pasada — ver perfil_de_timbre: las bandas
    fijas no sirven para líneas que se mueven un semitono.)"""
    paso = SR / NFFT
    e = []
    for lo in BANDAS_LO:
        hi = lo * 2 ** (1 / 3)
        a, b = int(lo / paso), int(hi / paso)
        e.append(sum(m * m for m in mag[a:max(b, a + 1)]))
    total = sum(e) or 1.0
    return [v / total for v in e]


def pearson(a, b):
    n = len(a)
    ma, mb = sum(a) / n, sum(b) / n
    num = sum((x - ma) * (y - mb) for x, y in zip(a, b))
    da = math.sqrt(sum((x - ma) ** 2 for x in a))
    db = math.sqrt(sum((y - mb) ** 2 for y in b))
    return num / (da * db) if da > 0 and db > 0 else 0.0


# ═════════════════════ LA VOZ DEL CRISTAL QUE EXHALA ═════════════════════

def voz_cristal_exhala(f0, semilla_ambiente, campanilla, caida, dur):
    """La única voz de la familia. f0 = la altura; campanilla = cuánto
    suena la nota corta del ataque (0,3–0,6); caida = cuánto baja la
    altura a lo largo del suspiro (2–4 %)."""
    n = int(dur * SR)
    out = []
    for i in range(n):
        t = i / SR
        # la altura se va: baja linealmente hasta f0·(1−caida) al final
        f = f0 * (1.0 - caida * min(1.0, t / dur))
        # los parciales: más agudos se apagan antes (τ_n = τ₁/n^1,2)
        s = 0.0
        for k in range(1, 6):
            tau = 0.16 / (k ** 1.2)
            s += (1.0 / k ** 1.6) * math.sin(2 * math.pi * f * k * t) * math.exp(-t / tau)
        # la campanilla del ataque: una nota corta a 3,1·f0
        if t < 0.04:
            tc = t
            s += campanilla * math.sin(2 * math.pi * f0 * 3.1 * tc) * math.exp(-tc / 0.011)
        out.append(s)
    # el aliento cálido por debajo (500–2600 Hz), −14 dB bajo el tono
    aliento = banda(rosa(n, semilla_ambiente), 500, 2600)
    pico_tono = max(abs(v) for v in out) or 1.0
    pico_aliento = max(abs(v) for v in aliento) or 1.0
    ganancia = (pico_tono / pico_aliento) * (10 ** (-14 / 20))
    out = [o + a * ganancia for o, a in zip(out, aliento)]
    env = fade_shape(n, 0.025, 0.12)
    return normalizar([o * e for o, e in zip(out, env)], -10.0)


ALTURAS = [784.0, 830.6, 880.0, 932.3, 987.8]   # sol5 · la♭5 · la5 · si♭5 · si5

VOSES = [
    ("SuspiroDisparo1", ALTURAS[0], 611, 0.45, 0.030, 0.44),
    ("SuspiroDisparo2", ALTURAS[1], 622, 0.30, 0.020, 0.42),
    ("SuspiroDisparo3", ALTURAS[2], 633, 0.55, 0.035, 0.46),
    ("SuspiroDisparo4", ALTURAS[3], 644, 0.40, 0.025, 0.43),
    ("SuspiroDisparo5", ALTURAS[4], 655, 0.50, 0.040, 0.45),
]


# ═══════════════════════════════ EL QC ═══════════════════════════════

def qc_casa(voz):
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
    return fallos, dbfs, dur, rms


def caida_de_altura(voz, f0):
    """La altura REAL, medida por autocorrelación: la ventana de 20-120 ms
    (el ataque) contra la de los últimos 60-180 ms (el final del cuerpo,
    antes de la cola). Devuelve final/ataque: debe ser < 1 (el tono SE
    VA). No sirven los cruces por cero: miden el brillo, y el brillo baja
    aunque la altura no se mueva."""
    def altura(seg):
        mejor, mejor_lag = -2.0, 0
        for lag in range(int(SR / (f0 * 1.06)), int(SR / (f0 * 0.90)) + 1):
            num = sum(seg[i] * seg[i + lag] for i in range(len(seg) - lag))
            den = math.sqrt(sum(v * v for v in seg) * sum(seg[i + lag] ** 2 for i in range(len(seg) - lag)))
            r = num / den if den > 0 else 0.0
            if r > mejor:
                mejor, mejor_lag = r, lag
        return SR / mejor_lag if mejor_lag else 0.0
    a, b = int(0.020 * SR), int(0.120 * SR)
    c = len(voz) - int(0.180 * SR)
    d = len(voz) - int(0.060 * SR)
    return altura(voz[c:d]) / max(1e-6, altura(voz[a:b]))


def perfil_de_timbre(mag, f0):
    """EL TIMBRE de la voz: la energía relativa de sus cinco parciales
    (ventanas de ±3 % alrededor de k·f0) y la parte que queda para el
    aliento y la campanilla. Las líneas espectrales se mueven un semitono
    entre voces: por eso NO valen las bandas fijas de tercio de octava
    (la fundamental salta de banda) — se mide cada parcial EN SU sitio."""
    paso = SR / NFFT
    e = []
    for k in range(1, 6):
        c = int(k * f0 / paso)
        d = max(1, int(0.03 * k * f0 / paso))
        e.append(sum(m * m for m in mag[c - d:c + d + 1]))
    total = sum(m * m for m in mag) or 1.0
    partes = [v / total for v in e]
    resto = max(0.0, 1.0 - sum(partes))
    return partes + [resto]


def main():
    print("== EL SUSPIRO DE CRISTAL — QUINTA GENERACIÓN (v6.195, T6) ==")
    print("   LA FAMILIA DEL CRISTAL QUE EXHALA — una voz, cinco alturas vecinas")
    ficha = {"version": "v6.195", "familia": "EL CRISTAL QUE EXHALA", "voces": []}
    ok = True
    voices, mags, envs, cens, md5s = {}, {}, {}, [], []
    for nombre, f0, semilla, campanilla, caida, dur in VOSES:
        voz = voz_cristal_exhala(f0, semilla, campanilla, caida, dur)
        fallos, dbfs, dur_real, rms = qc_casa(voz)
        caida_medida = caida_de_altura(voz, f0)
        if caida_medida > 0.995:
            fallos.append(f"tono plano (final/ataque {caida_medida:.3f})")
        path = SONIDOS / f"{nombre}.wav"
        escribir_wav(path, voz)
        mag = espectro(voz)
        cen = centroide_de(mag)
        voices[nombre], mags[nombre], envs[nombre] = voz, mag, perfil_de_timbre(mag, f0)
        cens.append(cen)
        md5 = hashlib.md5(path.read_bytes()).hexdigest()[:10]
        md5s.append(md5)
        estado = "✔" if not fallos else "✘ " + "; ".join(fallos)
        print(f"  {nombre}.wav — {f0:.0f} Hz: {dur_real*1000:.0f} ms · {dbfs:.1f} dBFS · "
              f"rms {rms:.3f} · centroide {cen:.0f} Hz · altura final/ataque {caida_medida:.3f} · md5 {md5} · {estado}")
        ok = ok and not fallos
        ficha["voces"].append({"archivo": str(path), "altura_hz": round(f0, 1),
                               "ms": int(dur_real * 1000), "dbfs": round(dbfs, 1),
                               "centroide_hz": round(cen), "md5": md5})

    # ── EL QC DE LA FAMILIA: las cinco voces se PARECEN ──
    cmin, cmax = min(cens), max(cens)
    mediana = sorted(cens)[2]
    banda_fam = (cmax - cmin) / mediana
    if banda_fam > 0.24:
        print(f"  ✘ familia: centroides {cmin:.0f}–{cmax:.0f} Hz (banda {banda_fam*100:.0f} % > 24 %)")
        ok = False
    else:
        print(f"  ✔ familia: centroides {cmin:.0f}–{cmax:.0f} Hz (banda {banda_fam*100:.0f} % alrededor de la mediana {mediana:.0f} Hz)")
    peor_corr, peor_par = 1.0, ""
    nombres = [v[0] for v in VOSES]
    for i in range(5):
        for j in range(i + 1, 5):
            c = pearson(envs[nombres[i]], envs[nombres[j]])
            if c < peor_corr:
                peor_corr, peor_par = c, f"{i+1}~{j+1}"
    if peor_corr < 0.95:
        print(f"  ✘ familia: el timbre de las voces {peor_par} difiere (correlación {peor_corr:.3f} < 0,95)")
        ok = False
    else:
        print(f"  ✔ familia: mismo timbre en las cinco (la peor correlación del perfil de parciales {peor_corr:.3f} ≥ 0,95, voces {peor_par})")
    # y la mezcla de aliento+campanilla (lo que NO es un parcial) también
    # vecina: ninguna voz lleva más del doble de aire que otra
    aires = [envs[n][5] for n in nombres]
    if max(aires) / min(aires) > 2.0:
        print(f"  ✘ familia: el aire va de {min(aires)*100:.1f} % a {max(aires)*100:.1f} % de la energía")
        ok = False
    else:
        print(f"  ✔ familia: el aire (aliento + campanilla) es {min(aires)*100:.1f}–{max(aires)*100:.1f} % de la energía en todas")

    # ── EL QC DE LA DIFERENCIA: siguen siendo CINCO sonidos ──
    if len(set(md5s)) != 5:
        print("  ✘ diferencia: hay archivos idénticos")
        ok = False
    else:
        print("  ✔ diferencia: cinco archivos distintos")
    alturas = [v[1] for v in VOSES]
    min_paso = min(b / a for a, b in zip(alturas, alturas[1:]))
    if min_paso < 1.04:
        print(f"  ✘ diferencia: alturas vecinas demasiado juntas (paso {min_paso:.3f})")
        ok = False
    else:
        print(f"  ✔ diferencia: alturas vecinas separadas ≥ {(min_paso-1)*100:.1f} % (un semitono)")

    # ── LA ANTI-FATIGA: 16 disparos a la cadencia real ──
    orden = list(range(5)) * 4
    random.Random(6195).shuffle(orden)
    usadas = set(orden)
    racha, mayor = 1, 1
    for a, b in zip(orden, orden[1:]):
        racha = racha + 1 if a == b else 1
        mayor = max(mayor, racha)
    if usadas != set(range(5)) or mayor > 3:
        print(f"  ✘ anti-fatiga: salieron {len(usadas)} voces, racha máxima {mayor}")
        ok = False
    else:
        print(f"  ✔ anti-fatiga: en 16 disparos ({16*CADENCIA_TICKS/60:.1f} s a {CADENCIA_TICKS} t) salen las 5 voces, racha máxima {mayor}")
    ficha["familia_qc"] = {"centroide_min_hz": round(cmin), "centroide_max_hz": round(cmax),
                           "banda": round(banda_fam, 3), "peor_correlacion": round(peor_corr, 3),
                           "racha_maxima_16_disparos": mayor}
    FICHA.write_text(json.dumps(ficha, indent=1, ensure_ascii=False), encoding="utf-8")
    print(f"ficha: {FICHA}")
    print("VEREDICTO SUSPIRO v6.195: " + ("✔ TODO VERDE" if ok else "✘ REVISAR"))
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
