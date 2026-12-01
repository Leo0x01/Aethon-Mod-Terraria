#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# sonidos_solcoronado_v6189.py — LOS DOS SONIDOS DEL SOL CORONADO (v6.189).
#
# La letra: «crea una nueva arma, sera un sol runico pero intenta ponerle una
# corona solar, arcos solares como un sol real». El arma suena como lo que es:
# un sol que se lanza (un soplo CÁLIDO + la campana grave de la familia de los
# soles, 330 Hz) y un sol que se apaga (una nova SUAVE: bruma rosa filtrada y
# un sub que cae de 90 a 45 Hz — el aliento, no el trueno de la Gigante).
#
# Se forjan con LA forja de la casa (forja_sonido_v6189: numpy + scipy, cero
# assets de terceros — R18) y pasan por SU puerta de calidad (qc_sonido) sobre
# el archivo REAL exportado:
#   · SolCoronadoDisparo.wav — 0,35 s · pico −12 dBFS · NADA por encima de 6 kHz
#   · SolCoronadoNova.wav    — 0,9 s  · pico −10 dBFS · nova suave
# Además del QC, el disparo mide él mismo la energía > 6 kHz del WAV decodificado.
#   python3 tools/sonidos_solcoronado_v6189.py            forja + QC + hoja + JSON
#   python3 tools/sonidos_solcoronado_v6189.py --qc       sólo la puerta de calidad
import json
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import forja_sonido_v6189 as F

AQUI = os.path.dirname(os.path.abspath(__file__))
SONIDOS = os.path.join(AQUI, "..", "AethonMod", "Content", "Sounds")
HOJA = os.path.join(AQUI, "hoja_sonidos_solcoronado_v6189.png")
JSON = os.path.join(AQUI, "sonidos_solcoronado_v6189.json")

PUERTA_AGUDOS_HZ = 6000.0   # la letra del coordinador: «sin agudos > 6 kHz»


def clip01(x):
    return np.clip(x, 0.0, 1.0)


def expo(a, b, x):
    """Barrido exponencial a→b (nunca lineal: el oído oye los octavos)."""
    return a * (b / a) ** clip01(x)


def energia_sobre_agudos(ruta, fc=PUERTA_AGUDOS_HZ):
    """Fracción de energía del archivo REAL por encima de fc (espectro del WAV decodificado)."""
    x = F.decodificar(ruta).mean(axis=1)
    X = np.fft.rfft(x * np.hanning(len(x)))
    f = np.fft.rfftfreq(len(x), 1.0 / F.SR)
    P = np.abs(X) ** 2
    return float(P[f >= fc].sum() / (P.sum() + 1e-20))


# ──────────────────────────────────────────────────────────────────────────
#  EL DISPARO (0,35 s): soplo cálido + campana grave de 330 Hz
# ──────────────────────────────────────────────────────────────────────────
def disparo():
    dur = 0.35
    fr = F.Forja(dur, semilla=6189)
    t, n, rng = fr.t, fr.n, fr.rng
    # LA CAMPANA GRAVE: los parciales de la familia (330 Hz) con el parcial 8,93
    # (2.947 Hz) atenuado de fábrica; muere en 0,11 s — el «tin» del sol al soltarse.
    campana = F.campana(330.0, t, 1.0006, 1.0) * F.golpe(n, 0.11, 0.004)
    # EL SOPLO CÁLIDO: ruido rosa por un pasa-bajos que se CIERRA (2.200 → 500 Hz
    # en los 0,35 s): el aliento caliente sale y se apaga — sin silbido.
    g = clip01(t / dur)
    soplo = F.filtro_variable(F.ruido_rosa(n, rng), "low", expo(2200.0, 500.0, g), octavas=1.0)
    soplo = soplo * F.globo(n, 0.06, 0.22, 1.3)
    # LA PUERTA ANTI-AGUDOS: Butterworth de 4º orden a 5,2 kHz sobre TODO (−6 dB a
    # 5,2 kHz, −24 dB por octava): nada medible por encima de 6 kHz.
    campana = F.pasa_bajos(campana, 5200.0, 4)
    soplo = F.pasa_bajos(soplo, 5200.0, 4)
    fr.mezclar(campana, 0.0, 0.55, 0.0, "campana")
    fr.mezclar(soplo, 0.0, 0.9, 0.0, "soplo")
    return fr, dur, {"pico_max_db": -12.0, "pico_min_db": -12.5, "max_agudos": 0.02,
                     "actos": [(0.0, "campana")], "ataque_min_s": 0.002,
                     "centroide_inicial": (150, 2500), "centroide_final": (100, 1500),
                     "descripcion": "soplo cálido + campana grave 330 Hz"}, None


# ──────────────────────────────────────────────────────────────────────────
#  LA NOVA (0,9 s): bruma rosa LP + sub 90→45 Hz — suave
# ──────────────────────────────────────────────────────────────────────────
def nova():
    dur = 0.9
    fr = F.Forja(dur, semilla=6189)
    t, n, rng = fr.t, fr.n, fr.rng
    # EL SUB: cae de 90 a 45 Hz en 0,5 s con un golpe suave (tau 0,22 s): el cuerpo
    # del sol apagándose — grave, largo, sin chasquido.
    sub = F.seno(expo(90.0, 45.0, t / 0.5), t) * F.golpe(n, 0.22, 0.006)
    # LA BRUMA ROSA: pasa-bajos a 1,4 kHz que se HINCHA a los 0,12 s y se disuelve
    # (globo de 0,55 s de semiancho): el círculo de bruma dorada abriéndose.
    bruma = F.pasa_bajos(F.ruido_rosa(n, rng), 1400.0, 2) * F.globo(n, 0.12, 0.55, 1.4)
    fr.mezclar(sub, 0.0, 0.8, 0.0, "nova")
    fr.mezclar(bruma, 0.0, 0.9, 0.0)
    return fr, dur, {"pico_max_db": -10.0, "pico_min_db": -10.5, "max_agudos": 0.05,
                     "actos": [(0.0, "nova")], "ataque_min_s": 0.004,
                     "centroide_inicial": (60, 2500), "centroide_final": (25, 1200),
                     "descripcion": "bruma rosa LP + sub 90→45 Hz"}, None


ACTOS = [
    ("SolCoronadoDisparo.wav", disparo, "el disparo — soplo cálido + campana 330 Hz"),
    ("SolCoronadoNova.wav", nova, "la nova suave — bruma rosa + sub 90→45 Hz"),
]


def main(argv):
    solo_qc = "--qc" in argv
    rutas, fichas, informes = [], [], []
    todo_ok = True
    for nombre, fn, rotulo in ACTOS:
        ruta = os.path.join(SONIDOS, nombre)
        if not solo_qc:
            fr, dur_total, espec, sala = fn()
            # el pico de la letra, no el −1 dB por defecto; 0,02 dB de margen porque el
            # redondeo a PCM16 deja el pico una fracción POR ENCIMA del techo exacto
            kw = dict(sala_mezcla=0.0, sala_cola=0.0, techo_db=espec["pico_max_db"] - 0.02)
            if sala:
                kw = dict(sala_mezcla=sala["sala_mezcla"], sala_cola=sala["sala_cola"],
                          **{k: v for k, v in sala.items() if k in ("t60", "predelay", "oscuridad", "bloques")})
            ficha = fr.exportar(ruta, **kw)
            fichas.append({"archivo": nombre, "rotulo": rotulo,
                           **{k: v for k, v in ficha.items() if k != "marcas"}, "marcas": ficha["marcas"]})
        espec = dict(espec or {})
        espec.setdefault("duracion", dur_total)
        espec.setdefault("tol_duracion", 0.15)
        r = F.qc_sonido(ruta, espec)
        m = r["medidas"]
        agudos6 = round(energia_sobre_agudos(ruta), 6)
        if nombre.startswith("SolCoronadoDisparo") and agudos6 > 0.001:
            r["fallos"].append("energia > 6 kHz = %.5f (> 0,001: la letra pide «sin agudos > 6 kHz»)" % agudos6)
        todo_ok = todo_ok and r["ok"]
        print("%s %-24s %s · %.2f s · pico %.2f dB · rms %.2f dB · cresta %.1f dB · ataque %.1f ms · centroides %d→%d Hz · agudos(>7k) %.3f · >6 kHz %.5f · tono puro %.1f dB" % (
            "✔" if r["ok"] else "✘", nombre, rotulo, m["duracion"], m["pico_db"], m["rms_db"], m["cresta_db"],
            m["ataque_s"] * 1000, m["centroide_inicial_hz"], m["centroide_final_hz"], m["agudos_ratio"], agudos6, m["tono_puro_db"]))
        for f_ in r["fallos"]:
            print("    ✘ " + f_)
        for f_ in r["avisos"]:
            print("    ⚠ " + f_)
        for ac in r["actos"]:
            print("    %s acto %-10s t=%6.3f s %s" % ("✔" if ac["ok"] else "✘", ac["etiqueta"], ac["t"],
                                                       ("subida %.4f" % ac["subida"]) if "subida" in ac else ""))
        rutas.append(ruta)
        informes.append({"archivo": nombre, "rotulo": rotulo, "ok": r["ok"], "fallos": r["fallos"], "avisos": r["avisos"],
                         "medidas": m, "energia_sobre_6khz": agudos6})
    if not solo_qc:
        F.hoja_espectrogramas(rutas, HOJA, "El Sol Coronado — disparo y nova (v6.189)", cols=1)
        with open(JSON, "w", encoding="utf-8") as f:
            json.dump({"archivos": fichas, "qc": informes}, f, ensure_ascii=False, indent=1)
        from PIL import Image
        im = Image.open(HOJA).convert("L")
        h = im.histogram()
        print("hoja: %s %s · no-blanco %.3f" % (os.path.relpath(HOJA), im.size, 1 - h[255] / sum(h)))
        print("json: %s" % os.path.relpath(JSON))
    print("VEREDICTO SONIDOS SOL CORONADO: %s" % ("✔ los dos en verde" if todo_ok else "✘ hay fallos"))
    return 0 if todo_ok else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
