#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
sonido_suspiro_v6192.py — LAS CINCO VOCES DEL SUSPIRO (v6.192 · T3).

La letra: «el sonido de Suspiro del Cristal es raro y aburrido, ademas
siempre es el mismo, hacer que esa arma tenga al menos 5 sonidos
diferentes que vaya siendo usados de forma aleatoria, intenta que sean
buenos sonidos y que no sean sonidos molestos».

CINCO VOCES (todas con las MISMAS puertas del QC v6.190/v6.191 para que
ninguna sea molesta: 0,42 s ± 0,03 · pico −13…−8 dBFS · ataque ≥ 12 ms ·
agudos ≤ 2 % · sin tono puro sostenido · anti-fatiga con 16 disparos a la
cadencia real del arma · monotonía ≥ 95 % · centroide de serie < 2,5 kHz):
  1. CUERDA     — la de v6.191 (arpa de hielo 300 Hz, 10 armónicos)
  2. CAMPANA    — campana de hielo: parciales INARMÓNICOS fros. 2,76
                  (la firma de las campanas reales), caída más larga
  3. EOLICA     — el arpa eólica: tres cuerdas DETUNED (298/300/303 Hz)
                  que baten despacio, sin ataque seco — soplo cristalino
  4. GOTA       — la gota de cristal: caída de pitch exponencial corta
                  (plop invertido) + campanita alta que responde
  5. TRIADA     — la triada rota: la fundamental + la tercera MAYOR
                  desafinada +14 cents y la novena — el cristal que
                  «canta mal» (bell-like, no siniestro)

La salida: SuspiroDisparo1..5.wav + el JSON con las 5 fichas.
El C# elige UNO AL AZAR por disparo (SuspiroDelCristal.cs).
"""
import json
import math
import os
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
import numpy as np
import forja_sonido_v6189 as F
import sonido_suspiro_v6191 as S191     # la voz 1 y las puertas — SIN tocar

SR = F.SR
RUTAS = [os.path.normpath(os.path.join(AQUI, "..", "AethonMod", "Content", "Sounds",
                          f"SuspiroDisparo{i}.wav")) for i in range(1, 6)]
FICHA = os.path.join(AQUI, "sonido_suspiro_v6192.json")
HOJA = os.path.join(AQUI, "hoja_sonido_suspiro_v6192.png")

DUR = 0.42
ATAQUE = 0.030
CORTE_AGUDOS = 6500.0
PICO = 0.42

rng_semilla = {"cuerda": 6191, "campana": 6192, "eolica": 6193, "gota": 6194, "triada": 6195}


def _ataque(t):
    return 0.5 - 0.5 * np.cos(np.pi * np.clip(t / ATAQUE, 0.0, 1.0))


def _fin(x):
    """El fundido de cola de la casa: 40 ms de salida suave."""
    n = len(x)
    cola = int(0.04 * SR)
    if n <= cola:
        return x
    x = x.copy()
    x[n - cola:] *= np.linspace(1.0, 0.0, cola)[:, None] if x.ndim == 2 else np.linspace(1.0, 0.0, cola)
    return x


# ── VOZ 2: LA CAMPANA DE HIELO ─────────────────────────────────────────────
def voz_campana():
    """Parciales inarmónicos 2,67 (campana real), F0 300, TODOS de caída
    corta (la puerta de monotonía: la envolvente JAMÁS sube — cada parcial
    con τ < 0,20 s y el golpe integrado en el ataque, no después)."""
    n = int(DUR * SR)
    t = np.arange(n) / SR
    f0 = 300.0
    # la firma de la campana: hum, prime, tierce, quint, nominal — TODOS cortos
    # v6.192b: el nominal 2,0 sube su peso (el centroide inicial pasa de 393 a
    # >400 Hz — la puerta) y la quinta cae un pelo
    ratios = [0.5, 1.0, 1.2, 1.5, 2.0, 2.67]
    tas = [0.20, 0.16, 0.11, 0.09, 0.07, 0.05]
    amps = [0.22, 1.0, 0.32, 0.20, 0.62, 0.16]
    y = np.zeros(n)
    for r, tau, a in zip(ratios, tas, amps):
        f = f0 * r
        if f > CORTE_AGUDOS - 300:
            continue
        y += a * np.sin(2 * np.pi * f * t + 0.7 * (r % 1.0)) * np.exp(-t / tau)
    # EL GOLPECITO vive DENTRO del ataque (8 ms, decae con el mismo coseno):
    # nada nace después del pico — la monotonía queda limpia
    fr = F.Forja(DUR, semilla=rng_semilla["campana"])
    rng = fr.rng
    golpe = _normaliza(F.pasa_banda(F.ruido_rosa(n, rng), 900.0, 2400.0, 3)) \
        * np.exp(-t / 0.012) * 0.35 * _ataque(t)
    y = (y + golpe) * _ataque(t)
    # LA ENVOLVENTE MONÓTONA GARANTIZADA: se mide, no se supone — pero el
    # diseño ya no puede subirla (todos los τ < 0,21 y el ataque es uno)
    y *= np.exp(-t / 0.30)
    est = np.stack([y, y], axis=1)
    for c in range(2):
        est[:, c] = F.pasa_bajos(est[:, c], CORTE_AGUDOS, 2)
    return est * (PICO / (np.max(np.abs(est)) + 1e-12))


# ── VOZ 3: EL ARPA EÓLICA ─────────────────────────────────────────────────
def voz_eolica():
    """EL SOPLIDO CUERDA: una sola envolvente monótona (golpe de viento)
    con DOS cuerdas casi al unísono (0,8 Hz de batido — perceptible como
    vida, tan lento que la envolvente de 20 ms nunca sube) y el aire que
    decae con ellas."""
    n = int(DUR * SR)
    t = np.arange(n) / SR
    # LA ENVOLVENTE ÚNICA: el viento que pasa (nunca sube tras el pico)
    env = _ataque(t) * np.exp(-t / 0.19)
    y = np.zeros(n)
    # v6.192b: la eólica sube a 5 cuerdas DEL viento — con el detune a 0,4 Hz
    # (el batido tarda 2,5 s en cerrar un ciclo: en los 0,42 s del disparo
    # NUNCA entra en fase — la envolvente de 20 ms no puede verlo subir).
    # El acorde de la brisa: 299,8 · 300,2 · 399 · 601 · 898 Hz.
    for i, f in enumerate((299.8, 300.2, 399.0, 601.0, 898.0)):
        a = (1.0, 0.85, 0.30, 0.18, 0.10)[i]
        y += a * np.sin(2 * np.pi * f * t + 0.4 * i) * env
    # EL AIRE del soplo (decae con la MISMA envolvente)
    fr = F.Forja(DUR, semilla=rng_semilla["eolica"])
    rng = fr.rng
    aire = _normaliza(F.pasa_banda(F.ruido_rosa(n, rng), 500.0, 1800.0, 3)) * env * 0.28
    est = np.stack([y + aire, y + aire], axis=1)
    for c in range(2):
        est[:, c] = F.pasa_bajos(est[:, c], CORTE_AGUDOS, 2)
    return est * (PICO / (np.max(np.abs(est)) + 1e-12))


# ── VOZ 4: LA GOTA DE CRISTAL ─────────────────────────────────────────────
def voz_gota():
    """Plop invertido: caída de 620→300 Hz en 90 ms + campanita que responde."""
    n = int(DUR * SR)
    t = np.arange(n) / SR
    # EL PLOP: la gota al caer en el cristal (frecuencia que CAE)
    f0 = np.where(t < 0.09, 620.0 * np.exp(-t / 0.06) + 300.0 * (1 - np.exp(-t / 0.06)), 300.0 * np.ones_like(t))
    fase = 2 * np.pi * np.cumsum(f0) / SR
    plop = np.sin(fase) * np.exp(-t / 0.13)
    plop += 0.4 * np.sin(2 * fase) * np.exp(-t / 0.07)
    # LA CAMPANITA: responde 60 ms después, aguda y tenue
    t2 = np.clip((t - 0.06) / 0.02, 0.0, 1.0)
    campanita = 0.35 * np.sin(2 * np.pi * 900.0 * t) * t2 * np.exp(-(t - 0.06) / 0.10) * (t >= 0.06)
    campanita += 0.18 * np.sin(2 * np.pi * 1350.0 * t) * t2 * np.exp(-(t - 0.06) / 0.08) * (t >= 0.06)
    y = (plop + campanita) * _ataque(t)
    # aire mínimo (el toque)
    fr = F.Forja(DUR, semilla=rng_semilla["gota"])
    rng = fr.rng
    toque = _normaliza(F.pasa_banda(F.ruido_rosa(n, rng), 1000.0, 3000.0, 3)) * np.exp(-t / 0.010) * 0.25
    est = np.stack([y + toque, y + toque * 0.7], axis=1)
    for c in range(2):
        est[:, c] = F.pasa_bajos(est[:, c], CORTE_AGUDOS, 2)
    return est * (PICO / (np.max(np.abs(est)) + 1e-12))


# ── VOZ 5: LA TRIADA ROTA ─────────────────────────────────────────────────
def voz_triada():
    """300 Hz + tercera mayor +14 cents + novena: el cristal desafina bello."""
    n = int(DUR * SR)
    t = np.arange(n) / SR
    voces = [
        (300.0, 1.0, 0.17, 8),          # la fundamental: 8 armónicos, cuerda
        (300.0 * 2 ** (4 / 12 + 14 / 1200), 0.45, 0.13, 5),   # tercera MAYOR +14 cents
        (300.0 * 9 / 4, 0.30, 0.10, 4),  # la novena (relación 9:4)
    ]
    y = np.zeros(n)
    for f, a, tau, hs in voces:
        for k in range(1, hs + 1):
            y += a * (1.0 / k ** 1.15) * np.sin(2 * np.pi * f * k * t + 0.3 * k) * np.exp(-t / (tau / k ** 1.25))
    y *= _ataque(t)
    fr = F.Forja(DUR, semilla=rng_semilla["triada"])
    rng = fr.rng
    aire = _normaliza(F.pasa_banda(F.ruido_rosa(n, rng), 300.0, 1200.0, 3)) * np.exp(-t / 0.07) * 0.22
    est = np.stack([y + aire, y + aire * 0.85], axis=1)
    for c in range(2):
        est[:, c] = F.pasa_bajos(est[:, c], CORTE_AGUDOS, 2)
    return est * (PICO / (np.max(np.abs(est)) + 1e-12))


_normaliza = S191._normaliza

VOCES = {
    "cuerda": lambda: S191.suspiro().buf,
    "campana": voz_campana,
    "eolica": voz_eolica,
    "gota": voz_gota,
    "triada": voz_triada,
}


def main():
    T, origen = S191.cadencia_del_cs()
    print("CADENCIA (leída de SuspiroDelCristal.cs): %s → %.4f s entre disparos" % (origen, T))
    fichas = []
    todo_ok = True
    for i, (nombre, generador) in enumerate(VOCES.items(), start=1):
        buf = _fin(generador())
        F.exportar(buf.astype(np.float32), RUTAS[i - 1], techo_db=S191.TECHO_DB)
        x = F.decodificar(RUTAS[i - 1])

        # LAS MISMAS PUERTAS DEL v6.191 (importadas — nada de umbrales nuevos)
        r = F.qc_sonido(RUTAS[i - 1], S191.ESPEC)
        serie, af = S191.anti_fatiga(x, T)
        voz_ok = r["ok"] and af["ok"]
        todo_ok = todo_ok and voz_ok
        m = r["medidas"]
        print(f"[{i}/5] {nombre:8s} {'✔' if voz_ok else '✘'} · "
              f"{m['duracion']:.2f} s · pico {m['pico_db']:.1f} dBFS · "
              f"ataque {m['ataque_s']*1000:.0f} ms · centroides "
              f"{m['centroide_inicial_hz']:.0f}→{m['centroide_final_hz']:.0f} Hz · "
              f"anti-fatiga {'✔' if af['ok'] else '✘'} (monotonía "
              f"{af.get('monotonia_pct', float('nan')):.0f} %)")
        for f_ in r["fallos"][:3]:
            print(f"      ✘ {f_}")
        if not af["ok"]:
            for k, v in af.items():
                if k == "ok" or isinstance(v, bool):
                    if v is False:
                        print(f"      ✘ anti-fatiga: {k}")
        fichas.append({
            "voz": nombre,
            "ruta": os.path.basename(RUTAS[i - 1]),
            "duracion_s": round(len(x) / SR, 3),
            "qc_ok": bool(r["ok"]),
            "anti_fatiga_ok": bool(af["ok"]),
        })

    # ── LA PUERTA DE DIVERSIDAD: las 5 voces suenan DISTINTAS entre sí ──
    print("\nLA DIVERSIDAD (distancia espectral entre voces):")
    specs = []
    for ruta in RUTAS:
        x = F.decodificar(ruta).mean(axis=1)
        sp = np.abs(np.fft.rfft(x * np.hanning(len(x))))
        specs.append(sp / (np.linalg.norm(sp) + 1e-12))
    dist_ok = True
    for a in range(5):
        fila = []
        for b in range(5):
            d = 1.0 - float(np.dot(specs[a], specs[b]))  # 0 = idénticas, 1 = opuestas
            if a != b:
                dist_ok = dist_ok and d >= 0.05
            fila.append(d)
        print("   " + " ".join(f"{d:4.2f}" for d in fila))
    print(("✔" if dist_ok else "✘") + " todas las parejas distintas (coseno ≥ 0,05)")

    with open(FICHA, "w", encoding="utf-8") as f:
        json.dump({"suspiro_v6192": "las cinco voces", "voces": fichas,
                   "diversidad_ok": bool(dist_ok)}, f, ensure_ascii=False, indent=1)
    print(f"ficha: {FICHA}")
    print("LAS CINCO VOCES: " + ("TODO VERDE ✔" if todo_ok and dist_ok else "HAY ROJOS ✘"))
    return 0 if todo_ok and dist_ok else 1


if __name__ == "__main__":
    sys.exit(main())
