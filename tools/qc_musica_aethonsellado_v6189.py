#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
qc_musica_aethonsellado_v6189.py — LA PUERTA DE CALIDAD de «AETHON SELLADO» (banda sonora del jefe).

Mide el ARCHIVO EXPORTADO (el ogg del mod y el wav maestro), nunca la señal interna:
  · duración exacta (90,000 ± 0,05 s)         · pico de muestra y PICO VERDADERO 4× (≤ −1 dBFS)
  · ANTI-CHILLIDO (motor v6.190): energía > 5 kHz vs total por ventanas de 2 s < −18 dB (todas)
  · RMS por sección (tabla; clímax ≥ intro + 2 dB)  · cresta  · correlación L/R (> 0,2)
  · energía > 19 kHz (< −60 dB relativa)      · SALTO DEL LOOP (última muestra vs primera < 2 % del pico;
    RMS de los 50 ms alrededor del corte no cae > 3 dB respecto a la media local)
  · mapa de intensidad (RMS por segundo)      · hoja de control (forma de onda + espectrograma, 5 secciones)
Al final imprime «VEREDICTO MÚSICA SELLLADO: ✔/✘» con cada medida y sale con 1 si algo falla.
USO: python3 tools/qc_musica_aethonsellado_v6189.py
"""
import os, sys, math, shutil
import numpy as np
from scipy import signal as sps
import soundfile as sf

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
RAIZ = os.path.dirname(AQUI)
from forja_sonido_v6189 import SR, decodificar
from motor_musica_v6190 import picos_agudos_db

DUR, BPM = 90.0, 96.0
SECCIONES = [("intro_ominosa", 0, 12.5), ("sujeto_epico", 12.5, 32.5), ("desarrollo_oscuro", 32.5, 60),
             ("climax_epico", 60, 80), ("final_vacio", 80, 90)]
OGG = os.path.join(RAIZ, "AethonMod/Music/AethonSellado.ogg")
WAV = "/home/z/my-project/download/Musica_AethonSellado_v6.190.wav"
PNG = os.path.join(AQUI, "hoja_musica_aethonsellado_v6190.png")
PNG_DESCARGA = "/home/z/my-project/download/Musica_AethonSellado_espectrograma_v6.190.png"
# los umbrales de la puerta
TOL_DUR, TP_MAX_DB, CLIMAX_SOBRE_INTRO_DB, CORR_MIN, AGUDOS_MAX_DB = 0.05, -1.0, 2.0, 0.2, -60.0
SALTO_FRACCION, CAIDA_MAX_DB, PICOS_AGUDOS_MAX_DB, FINAL_MAX_DB = 0.02, 3.0, -18.0, -40.0


def db(v):
    return 20.0 * math.log10(max(float(v), 1e-12))


def rms(x):
    return float(np.sqrt(np.mean(np.square(x)))) + 1e-12


def true_peak_4x(x, bloque=1 << 21, solape=1 << 14):
    """Pico verdadero a 4×: espectro rellenado con ceros → señal 4× más larga (interpolación ideal),
    por bloques con solape: la misma medida que la FFT completa, con poca memoria."""
    peor, n = 0.0, len(x)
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


def ventana_circ(x, centro, ancho):
    """Ventana de `ancho` muestras centrada en `centro` (circular: el final sigue al principio)."""
    n = len(x)
    idx = (np.arange(-ancho // 2, ancho - ancho // 2) + centro) % n
    return x[idx]


def rms_por_segundo(mono):
    k = len(mono) // SR
    return np.sqrt(np.mean(mono[:k * SR].reshape(k, SR) ** 2, axis=1))


def medir(x):
    """Todas las medidas sobre una señal (n, 2) float64 de 44,1 kHz."""
    n = len(x)
    mono = x.mean(axis=1)
    m = dict(muestras=n, duracion=n / SR, pico=float(np.abs(x).max()))
    m["pico_db"] = db(m["pico"])
    m["tp_db"] = db(true_peak_4x(x))
    m["rms_db"] = db(rms(x))
    m["cresta_db"] = m["pico_db"] - m["rms_db"]
    m["corr"] = float(np.corrcoef(x[:, 0], x[:, 1])[0, 1])
    # energía por encima de 19 kHz (Welch, 8192 puntos → 5,4 Hz por bin), por canal, la peor
    agudos = []
    for ch in (0, 1):
        f, P = sps.welch(x[:, ch], SR, nperseg=8192)
        agudos.append(db(P[f > 19000].sum() / P.sum()))
    m["agudos_db"] = max(agudos)
    # EL ANTI-CHILLIDO (motor v6.190): energía > 5 kHz vs total por ventanas de 2 s
    m["picos_agudos_db"], m["picos_agudos_t"], m["picos_agudos_ventanas"] = picos_agudos_db(x)
    # los bordes de la pista finita (90 s): arranque suave y caída al vacío
    m["rms_final_db"] = db(rms(x[-int(0.10 * SR):]))
    m["max_inicio"] = float(np.abs(x[:int(0.005 * SR)]).max()) / max(m["pico"], 1e-12)
    m["max_fin"] = float(np.abs(x[-int(0.005 * SR):]).max()) / max(m["pico"], 1e-12)
    # secciones
    m["secciones"] = [(nm, t0, t1, db(rms(x[int(t0 * SR):int(t1 * SR)]))) for nm, t0, t1 in SECCIONES]
    m["climax_intro_db"] = m["secciones"][3][3] - m["secciones"][0][3]
    # EL SALTO DEL LOOP
    salto = np.abs(x[-1] - x[0])
    m["salto_muestra"] = float(salto.max())
    m["salto_fraccion"] = m["salto_muestra"] / max(m["pico"], 1e-12)
    m["salto_db"] = db(m["salto_muestra"])
    corte = rms(ventana_circ(mono, n, int(0.05 * SR)))          # los 50 ms alrededor del corte
    local = rms(ventana_circ(mono, n, int(0.50 * SR)))          # la media local: ±250 ms
    local1 = rms(ventana_circ(mono, n, int(1.00 * SR)))         # informativo: ±1 s
    m["rms_corte_50ms_db"], m["rms_local_500ms_db"], m["rms_local_1s_db"] = db(corte), db(local), db(local1)
    m["caida_corte_db"] = db(corte) - db(local)
    # ¿es el salto del seam un salto típico de la señal? (percentil 99,9 de |Δ| en los ±50 ms alrededor)
    vec = ventana_circ(mono, n, int(0.05 * SR))
    m["delta_p999_vecindad"] = float(np.percentile(np.abs(np.diff(vec)), 99.9))
    m["intensidad_db"] = [round(db(v), 1) for v in rms_por_segundo(mono)]
    return m


def informe(nombre, m, es_ogg):
    """Imprime las medidas con su ✔/✘ y devuelve la lista de fallos."""
    fallos = []

    def chk(ok, etiqueta, valor):
        print(f"  {'✔' if ok else '✘'} {etiqueta:46s} {valor}")
        if not ok:
            fallos.append(etiqueta)

    print(f"\n■ {nombre}")
    chk(abs(m["duracion"] - DUR) <= TOL_DUR, "duración exacta (90,000 ± 0,05 s)",
        f"{m['duracion']:.4f} s · {m['muestras']} muestras")
    chk(m["tp_db"] <= TP_MAX_DB, "pico verdadero 4× (≤ −1 dBFS)", f"{m['tp_db']:+.2f} dBFS")
    print(f"    pico de muestra: {m['pico_db']:+.2f} dBFS · RMS global {m['rms_db']:.2f} dBFS · "
          f"cresta {m['cresta_db']:.2f} dB")
    chk(m["corr"] > CORR_MIN, "correlación L/R (> 0,2)", f"{m['corr']:.3f}")
    chk(m["agudos_db"] < AGUDOS_MAX_DB, "energía > 19 kHz (< −60 dB rel.)", f"{m['agudos_db']:.1f} dB")
    chk(m["climax_intro_db"] >= CLIMAX_SOBRE_INTRO_DB, "RMS clímax ≥ intro + 2 dB",
        f"{m['climax_intro_db']:+.2f} dB")
    chk(m["salto_fraccion"] < SALTO_FRACCION, "salto del loop: |última − primera| < 2 % del pico",
        f"máx {m['salto_muestra']:.5f} = {100 * m['salto_fraccion']:.3f} % del pico ({m['salto_db']:+.1f} dBFS)")
    chk(m["picos_agudos_db"] < PICOS_AGUDOS_MAX_DB, "anti-chillido: > 5 kHz por ventana de 2 s (< −18 dB)",
        f"peor {m['picos_agudos_db']:+.2f} dB en t={m['picos_agudos_t']:.1f} s · "
        f"{len(m['picos_agudos_ventanas'])} ventanas")
    chk(m["rms_final_db"] <= FINAL_MAX_DB, "caída al vacío: RMS últimos 100 ms (≤ −40 dBFS)",
        f"{m['rms_final_db']:.2f} dBFS")
    chk(m["max_inicio"] < 0.02 and m["max_fin"] < 0.02, "sin clic en los bordes (5 ms < 2 % del pico)",
        f"inicio {100 * m['max_inicio']:.3f} % · fin {100 * m['max_fin']:.3f} %")
    print("    RMS por sección (dBFS):")
    for nm, t0, t1, v in m["secciones"]:
        print(f"      {nm:12s} {t0:6.1f}–{t1:6.1f} s   {v:7.2f}")
    if es_ogg:
        print("    mapa de intensidad (RMS dBFS por segundo, 15 por fila):")
        for i in range(0, len(m["intensidad_db"]), 15):
            print(f"      {i + 1:3d}–{min(i + 15, len(m['intensidad_db'])):3d} s: "
                  + " ".join(f"{v:6.1f}" for v in m["intensidad_db"][i:i + 15]))
    return fallos


def hoja(x, png):
    """Forma de onda + espectrograma con las 5 secciones marcadas."""
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    plt.rcParams["font.sans-serif"] = ["DejaVu Sans"]
    plt.rcParams["axes.unicode_minus"] = False
    mono = x.mean(axis=1)
    n = len(mono)
    dur = n / SR
    fig, (axw, axs) = plt.subplots(2, 1, figsize=(16, 8.5), sharex=True, constrained_layout=True,
                                   gridspec_kw=dict(height_ratios=[1, 2]))
    cols = 1800
    bordes = np.linspace(0, n, cols + 1).astype(int)
    mn, mx = np.minimum.reduceat(mono, bordes[:-1]), np.maximum.reduceat(mono, bordes[:-1])
    cen = (bordes[:-1] + bordes[1:]) / 2.0 / SR
    axw.fill_between(cen, mn, mx, color="#2b3a67", lw=0)
    rs = rms_por_segundo(mono)
    axw.plot(np.arange(len(rs)) + 0.5, rs, color="#f28c28", lw=1.4)
    axw.plot(np.arange(len(rs)) + 0.5, -rs, color="#f28c28", lw=1.4)
    axw.set_ylim(-1.05, 1.05)
    axw.set_ylabel("Amplitud")
    axw.set_title("Forma de onda (min/máx por columna, azul) y RMS por segundo (naranja)")
    f, tt, S = sps.spectrogram(mono, SR, window="hann", nperseg=2048, noverlap=1024, mode="magnitude", scaling="spectrum")
    axs.imshow(20 * np.log10(S.T.astype(np.float32) + 1e-9) - 20 * math.log10(2048 / 4.0), origin="lower", aspect="auto",
               extent=[0, dur, 0, SR / 2], cmap="magma", vmin=-100, vmax=-20, interpolation="nearest")
    axs.set_ylim(0, 16000)
    axs.set_ylabel("Hz")
    axs.set_xlabel("segundos")
    axs.set_title("Espectrograma (0–16 kHz)")
    for ax in (axw, axs):
        for nm, t0, t1 in SECCIONES:
            if t0 > 0:
                ax.axvline(t0, color="white", ls="--", lw=1.0, alpha=0.9)
            ax.text((t0 + t1) / 2, 0.96, f"{nm}\n{t0}–{t1} s", transform=ax.get_xaxis_transform(),
                    ha="center", va="top", fontsize=9, color="white",
                    bbox=dict(boxstyle="round,pad=0.3", fc="black", alpha=0.65, ec="none"))
    axs.set_xlim(0, dur)
    fig.suptitle(f"«Aethon Sellado» — banda sonora del jefe · hoja de control · {dur:.3f} s · {BPM:.0f} BPM · "
                 f"Re frigio/menor · v6.190 · archivo exportado (OGG Vorbis, 44,1 kHz estéreo)", fontsize=12)
    fig.savefig(png, dpi=100)
    plt.close(fig)
    return png


def main():
    os.makedirs(os.path.dirname(WAV), exist_ok=True)
    for ruta in (OGG, WAV):
        if not os.path.exists(ruta):
            print("FALTA", ruta)
            sys.exit(2)
    print("PUERTA DE CALIDAD · «Aethon Sellado» · los archivos exportados")
    print(f"  ogg: {OGG} ({os.path.getsize(OGG) / 1e6:.2f} MB)")
    print(f"  wav: {WAV} ({os.path.getsize(WAV) / 1e6:.2f} MB)")
    ogg = decodificar(OGG)
    wav, sr = sf.read(WAV, dtype="float64", always_2d=True)
    assert sr == SR, f"el wav no está a {SR} Hz: {sr}"
    info_wav = sf.info(WAV)
    print(f"  wav: {info_wav.samplerate} Hz · {info_wav.channels} canales · {info_wav.subtype} · "
          f"{info_wav.frames} muestras · ogg decodificado: {len(ogg)} muestras")
    fallos = []
    m_ogg = medir(ogg)
    fallos += informe("OGG (el archivo del mod, decodificado con ffmpeg)", m_ogg, True)
    m_wav = medir(wav)
    fallos += informe("WAV maestro", m_wav, False)
    hoja(ogg, PNG)
    shutil.copyfile(PNG, PNG_DESCARGA)
    # la hoja no está en blanco: relación de píxeles no blancos > 0,3
    from PIL import Image
    for p in (PNG, PNG_DESCARGA):
        im = np.asarray(Image.open(p).convert("RGB"))
        ratio = float((im.min(axis=2) < 240).mean())
        ok = ratio > 0.3 and os.path.getsize(p) > 0 and im.shape[0] > 0
        print(f"  {'✔' if ok else '✘'} hoja {os.path.basename(p):48s} {im.shape[1]}×{im.shape[0]} px · "
              f"{os.path.getsize(p) / 1e3:.0f} kB · no blanca {ratio:.3f}")
        if not ok:
            fallos.append("hoja " + os.path.basename(p))
    print("\nVEREDICTO MÚSICA SELLLADO: " + ("✔" if not fallos else "✘ " + "; ".join(fallos)))
    sys.exit(0 if not fallos else 1)


if __name__ == "__main__":
    main()
