#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
sonido_suspiro_v6189.py — EL SUSPIRO DEL CRISTAL: EL SONIDO QUE NO CANSA (v6.189).

LA LETRA: «crea una nueva arma simple que dispare el mismo proyectil basico
que el grimorio del eterno, pero para esta nueva arma crea un efecto de sonido
al disparar, el efecto de sonido debe ser uno que a la larga no sea molesto, ni
tedioso, ni aburrido, y debe ser relajante, es un efecto de sonido que se debe
escuchar con cada disparo de esta nueva arma».

EL DISEÑO (decidido antes de sintetizar; aquí solo se ajusta si el QC obliga):
  · una campana de FM: porta 220 Hz, razón 3,5 (moduladora 770 Hz), índice
    0,18 + 0,85·exp(−t/0,11) — los laterales brillantes se apagan en ~0,1 s
    y queda el tono grave y redondo (ningún pito que canse)
  · la octava baja (110 Hz) a −9 dB: el cuerpo
  · un soplo de ruido rosa pasa-banda 600–2400 Hz (orden 3), DISTINTO en L y R
    → el aire del suspiro y el ancho estéreo; además es el piso que mantiene
    los laterales de la campana por debajo del umbral de «tono puro» (QC)
  · ataque de coseno 18 ms (sin clic) · taús 0,09 (soplo) / 0,105 (campana)
  · cuerpo 0,42 s · techo −11 dBFS · nada por encima de ~7 kHz
  · poca sala y OSCURA: mezcla 0,08, cola 0,22 s, t60 0,55, oscuridad 2,2 kHz
    (el archivo mide 0,64 s) — la corrección v6.189 de los dos rojos: antes la
    cola era 0,50 s con mezcla 0,12 y el final medía el SUELO DE RUIDO de la
    sala (centroide final 5.583 Hz > 2.200) y la reverb coherente competía con
    el cuerpo decaído (monotonía 93,8 % < 95 %)

LA PUERTA ANTI-FATIGA (la razón de ser del arma): 16 disparos seguidos a la
CADENCIA REAL del arma — leída del .cs con leer_constantes (CadenciaTicks) —
sumados como los suma el mezclador del juego. El archivo (0,64 s) dura más que
la cadencia (0,367 s): hasta 2 copias suenan a la vez (el arma permite
MaxInstances 3). Se mide sobre esa serie:
  1. RMS por copia (su hueco: desde que nace hasta que nace la siguiente),
     desviación < 0,5 dB → la energía NO se acumula ni se va
  2. DC: |media| < 0,002 por canal
  3. envolvente RMS de 20 ms de cada copia SIN batidos: tras el ataque es
     monótona decreciente en ≥ 95 % de sus muestras (paso de 10 ms: al paso de
     1 ms el propio estimador de 20 ms lleva un rizo de ±1–2 % —los términos
     cruzados 110/220 Hz y el ruido— mayor que la pendiente de 0,95 % por paso,
     así que a 1 ms NO se miden batidos sino el rizo; a 10 ms la caída es 9 %
     por paso y un batido de 0,5 dB se ve enseguida)
  4. centroide espectral de la serie < 2,2 kHz
  5. ninguna copia recorta: pico de la serie < −9 dBFS

  python3 tools/sonido_suspiro_v6189.py        genera + QC + anti-fatiga + hoja
  python3 tools/sonido_suspiro_v6189.py --qc   solo mide el archivo que ya existe
"""
import json
import math
import os
import re
import sys
import tempfile

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
import numpy as np
import forja_sonido_v6189 as F

SR = F.SR
CS = os.path.join(AQUI, "..", "AethonMod", "Content", "Weapons", "Suspiro", "SuspiroDelCristal.cs")
RUTA = os.path.normpath(os.path.join(AQUI, "..", "AethonMod", "Content", "Sounds", "SuspiroDisparo.wav"))
FICHA = os.path.join(AQUI, "sonido_suspiro_v6189.json")
HOJA = os.path.join(AQUI, "hoja_sonido_suspiro_v6189.png")

# ══════════════════ EL DISEÑO ══════════════════
DUR = 0.42                      # el cuerpo, sin la sala
COLA = 0.22                     # la cola de la sala (v6.189: era 0,50 → el QC medía el suelo de ruido)
PORTA = 220.0                   # la campana de FM
RAZON = 3.5                     # moduladora = 770 Hz
INDICE_BASE, INDICE_BRILLO, TAU_INDICE = 0.18, 0.85, 0.11
OCTAVA_DB = -9.0                # la octava baja (110 Hz)
BANDA, ORDEN_BANDA = (600.0, 2400.0), 3
ATAQUE = 0.018                  # ataque de coseno
TAU_SOPLO, TAU_CAMPANA = 0.09, 0.105
SOPLO_DB = -7.0                 # el pico del soplo respecto al pico de la campana
TECHO_DB = -11.0
CORTE_AGUDOS = 7000.0           # nada por encima de ~7 kHz
# LA SALA es corta y oscura a propósito (v6.189, la corrección de los 2 rojos):
# con mezcla 0,12 y cola 0,50 la reverb coherente competía con el cuerpo decaído
# (+0,3…0,9 dB hacia 80–110 ms → monotonía 93,8 %) y el último tercio del archivo
# era la cola a nivel de suelo de ruido: el QC medía la SALA, no el sonido
# (centroide final 5.583 Hz). Arreglo honesto, se ajusta el sonido: cola 0,22 s,
# mezcla 0,08 y oscuridad 2.200 Hz (la cola muere grave). NOTA de bug: ahora
# finalizar() SÍ recibe `oscuridad` — se declaraba 3.500 aquí pero no se pasaba
# al exportar y la sala usaba su default 7.000 Hz: la cola salía aún más
# brillante de lo diseñado. Y la SALA se cambia de habitación (semilla 1 → 3):
# las reflexiones tempranas (23–90 ms) llevan copias del ataque y con la semilla
# 1 su peine hinchaba el cuerpo de 220 Hz justo a los 80–110 ms; con la semilla 3
# el peine no lo hinchó en NINGUNA de las 16 copias (monotonía 100 %) — misma
# cola, misma oscuridad, misma mezcla: solo otra habitación.
SALA = dict(mezcla=0.08, cola=COLA, t60=0.55, predelay=0.02, oscuridad=2200.0, semilla=3)
N_COPIAS = 16
VENTANA_ENV, PASO_MONOTONA = 0.020, 0.010

# la puerta de calidad del archivo exportado (una pasada)
ESPEC = {
    "duracion": round(DUR + COLA, 3), "tol_duracion": 0.03,   # cuerpo 0,42 + cola 0,22
    "pico_min_db": -14.0, "pico_max_db": -9.0,
    "tono_puro_db": 26.0,
    "max_agudos": 0.02,
    "centroide_inicial": (300, 2200), "centroide_final": (300, 2200),
    "ataque_min_s": 0.010,          # el ataque suave de 18 ms es obligatorio (sin clic)
    "actos": [(0.0, "suspiro")],
    "descripcion": "El Suspiro del Cristal — el disparo que no cansa (v6.189)",
}

# los umbrales de la puerta anti-fatiga
UMBRALES = dict(rms_desviacion_db=0.5, dc=0.002, monotona=0.95, centroide_hz=2200.0, pico_db=-9.0)


def _db(v):
    return 20.0 * math.log10(max(float(v), 1e-12))


def _normaliza(x):
    """Pico a 1 (el ruido filtrado pierde amplitud al pasar por la banda)."""
    return x / (np.max(np.abs(x)) + 1e-12)


def cadencia_del_cs():
    """La cadencia REAL del arma, leída del .cs: la constante CadenciaTicks si
    existe; si no, el `useTime = N` de SetDefaults. Nunca un número copiado a mano."""
    try:
        K = F.leer_constantes(CS, ["CadenciaTicks"])
        return F.ticks(K["CadenciaTicks"]), "CadenciaTicks = %d" % int(K["CadenciaTicks"])
    except KeyError:
        with open(CS, encoding="utf-8") as f:
            m = re.search(r"useTime\s*=\s*(\d+)\s*;", f.read())
        if not m:
            raise
        return F.ticks(int(m.group(1))), "useTime = %s" % m.group(1)


# ══════════════════ LA SÍNTESIS ══════════════════
def componentes():
    """Las voces por separado (para la autopsía): campana, octava, cuerpo, soplo."""
    fr = F.Forja(DUR, semilla=6189)
    t, n, rng = fr.t, fr.n, fr.rng
    # EL ATAQUE de coseno: 18 ms sin escalón (el clic de arranque es lo primero que cansa)
    ataque = 0.5 - 0.5 * np.cos(np.pi * np.clip(t / ATAQUE, 0.0, 1.0))
    # LA CAMPANA de FM: el índice se apaga → los laterales (550 / 990 Hz) brillan
    # un instante y dejan la porta grave y redonda
    indice = INDICE_BASE + INDICE_BRILLO * np.exp(-t / TAU_INDICE)
    campana = F.fm(PORTA, PORTA * RAZON, indice, t) * F.golpe(n, TAU_CAMPANA, 0.0) * ataque
    octava = F.seno(PORTA / 2.0, t) * F.golpe(n, TAU_CAMPANA, 0.0) * 10.0 ** (OCTAVA_DB / 20.0) * ataque
    # EL SOPLO: ruido rosa en 600–2400 Hz, una realización por canal (ancho real)
    soplo = np.stack([
        _normaliza(F.pasa_banda(F.ruido_rosa(n, rng), BANDA[0], BANDA[1], ORDEN_BANDA)) * F.golpe(n, TAU_SOPLO, 0.0)
        for _ in range(2)
    ], axis=1) * (ataque[:, None] * 10.0 ** (SOPLO_DB / 20.0))
    return campana, octava, campana + octava, soplo


def suspiro():
    """El cuerpo (0,42 s, estéreo crudo) — la mezcla sale con pico 0,5 para que el
    limitador suave del master (rodilla en 0,7) JAMÁS toque el ataque."""
    _, _, cuerpo, soplo = componentes()
    fr = F.Forja(DUR, semilla=6189)
    fr.mezclar(cuerpo, 0.0, 1.0, 0.0, "suspiro")
    fr.mezclar(soplo, 0.0, 1.0)
    # NADA por encima de ~7 kHz (los agudos sostenidos fatigan): pasa-bajos por canal
    for c in range(2):
        fr.buf[:, c] = F.pasa_bajos(fr.buf[:, c], CORTE_AGUDOS, 2)
    fr.buf *= 0.5 / (np.max(np.abs(fr.buf)) + 1e-12)
    return fr


# ══════════════════ LA PUERTA ANTI-FATIGA ══════════════════
def anti_fatiga(x, T, n_copias=N_COPIAS):
    """x: el archivo REAL exportado (n, 2). T: la cadencia en s. Devuelve las medidas."""
    paso = int(round(T * SR))
    serie = np.zeros((paso * (n_copias - 1) + len(x), 2))
    for k in range(n_copias):
        serie[k * paso: k * paso + len(x)] += x          # el juego SUMA las instancias
    m = serie.mean(axis=1)
    res = {"n_copias": n_copias, "cadencia_s": round(T, 4), "duracion_serie_s": round(len(serie) / SR, 3),
           "instancias_solapadas": int(math.ceil(len(x) / float(paso)))}
    # 1) RMS por copia — su hueco: desde que nace hasta que nace la siguiente
    rms_db = np.array([_db(np.sqrt(np.mean(serie[k * paso:(k + 1) * paso] ** 2))) for k in range(n_copias)])
    res["rms_db"] = [round(float(v), 3) for v in rms_db]
    res["rms_desviacion_db"] = round(float(rms_db.max() - rms_db.min()), 4)
    # 2) DC
    res["dc"] = round(float(np.max(np.abs(serie.mean(axis=0)))), 6)
    # 3) envolvente RMS de 20 ms de cada copia, sin batidos
    env, pe = F._envelope_rms(serie, ventana_s=VENTANA_ENV, paso_s=0.001)
    w = int(round(VENTANA_ENV / pe))
    fracs = {}
    for salto_ms in (1, 5, 10):
        salto = max(1, int(round(salto_ms * 1e-3 / pe)))
        fracs[salto_ms] = []
        for k in range(n_copias):
            i0 = int(round(k * T / pe))
            i1 = int(round((k + 1) * T / pe)) - w          # cada ventana DENTRO de su hueco
            e = env[i0:i1]
            ip = int(np.argmax(e))                          # fin del ataque
            d = np.diff(e[ip::salto])
            fracs[salto_ms].append(float(np.mean(d < 0)))
    res["monotona_por_copia"] = [round(v, 4) for v in fracs[int(PASO_MONOTONA * 1000)]]
    res["monotona_min"] = round(min(fracs[int(PASO_MONOTONA * 1000)]), 4)
    res["monotona_media"] = round(float(np.mean(fracs[int(PASO_MONOTONA * 1000)])), 4)
    res["monotona_paso_ms"] = int(PASO_MONOTONA * 1000)
    res["monotona_informativa"] = {"%d ms" % s: round(float(np.mean(v)), 4) for s, v in fracs.items()}
    # 4) centroide espectral de la serie (ponderado en potencia)
    X = np.fft.rfft(m * np.hanning(len(m)))
    f = np.fft.rfftfreq(len(m), 1.0 / SR)
    e = np.abs(X) ** 2
    res["centroide_hz"] = round(float((f * e).sum() / (e.sum() + 1e-12)), 1)
    # 5) pico (ninguna copia recorta)
    picos = np.array([np.max(np.abs(serie[k * paso:(k + 1) * paso])) for k in range(n_copias)])
    res["pico_db"] = round(_db(np.max(np.abs(serie))), 3)
    res["pico_por_copia_db"] = [round(_db(v), 2) for v in picos]
    res["recortes"] = int(np.sum(np.abs(serie) >= 0.999))
    # el veredicto
    res["ok"] = bool(res["rms_desviacion_db"] < UMBRALES["rms_desviacion_db"] and res["dc"] < UMBRALES["dc"]
                     and res["monotona_min"] >= UMBRALES["monotona"] and res["centroide_hz"] < UMBRALES["centroide_hz"]
                     and res["pico_db"] < UMBRALES["pico_db"] and res["recortes"] == 0)
    return serie, res


# ══════════════════ MAIN ══════════════════
def main(argv):
    solo_qc = "--qc" in argv
    T, origen = cadencia_del_cs()
    print("CADENCIA (leída de SuspiroDelCristal.cs): %s → %.4f s entre disparos" % (origen, T))
    if not solo_qc:
        fr = suspiro()
        cruda = fr.finalizar(SALA["mezcla"], SALA["cola"], t60=SALA["t60"],
                             predelay=SALA["predelay"], oscuridad=SALA["oscuridad"], semilla=SALA["semilla"])
        pico_crudo = float(np.max(np.abs(cruda)))
        assert pico_crudo < 0.7, "el limitador suave del master tocaría el ataque (pico crudo %.3f)" % pico_crudo
        ficha_archivo = F.exportar(cruda, RUTA, techo_db=TECHO_DB, fundido_out=0.03)
        ficha_archivo["marcas"] = list(fr.marcas)
        print("archivo: %s · %d bytes · %.3f s (cuerpo %.2f + cola %.2f) · pico crudo %.3f (limitador quieto)" % (
            RUTA, ficha_archivo["bytes"], ficha_archivo["duracion"], DUR, COLA, pico_crudo))
    else:
        ficha_archivo = None

    # ─── LA PUERTA DE CALIDAD del archivo exportado ───
    r = F.qc_sonido(RUTA, ESPEC)
    m = r["medidas"]
    qc_ok = r["ok"]
    print("%s QC archivo · %.3f s · pico %.2f dBFS · rms %.2f dB · cresta %.2f dB · ataque %.1f ms · centroides %d→%d Hz · agudos %.4f · tono puro %s dB%s · cor %.3f · dc %.4f" % (
        "✔" if qc_ok else "✘", m["duracion"], m["pico_db"], m["rms_db"], m["cresta_db"], m["ataque_s"] * 1000,
        m["centroide_inicial_hz"], m["centroide_final_hz"], m["agudos_ratio"], m["tono_puro_db"],
        (" (peor a %.0f Hz, t=%.2f s)" % (m["tono_puro_hz"], m["tono_puro_t"])) if m.get("tono_puro_db") is not None else "",
        m["correlacion_estereo"], m["dc"]))
    for f_ in r["fallos"]:
        print("    ✘ " + f_)
    for f_ in r["avisos"]:
        print("    ⚠ " + f_)

    # ─── LA PUERTA ANTI-FATIGA sobre el archivo real ───
    x = F.decodificar(RUTA)
    serie, af = anti_fatiga(x, T)

    if "--diag" in argv:
        # AUTOPSÍA: dónde deja la envolvente de bajar (campana · +octava · seco · sala · archivo)
        fr = suspiro()
        campana, octava, _, _ = componentes()
        cruda = fr.finalizar(SALA["mezcla"], SALA["cola"], t60=SALA["t60"], predelay=SALA["predelay"],
                             oscuridad=SALA["oscuridad"], semilla=SALA["semilla"])
        seco = F.sala(fr.buf, mezcla=0.0, cola=SALA["cola"])          # exactamente lo seco dentro de cruda
        vent = dict(ventana_s=VENTANA_ENV, paso_s=0.010)
        e_cam = F._envelope_rms(campana, **vent)[0]
        e_co = F._envelope_rms(campana + octava, **vent)[0]
        e_seco = F._envelope_rms(seco, **vent)[0]
        e_wet = F._envelope_rms(cruda - seco, **vent)[0]
        e_tot = F._envelope_rms(x, **vent)[0]
        y = F.master(cruda, techo_db=TECHO_DB, fundido_out=0.03)
        print("¿archivo == master(cruda)? · |Δ|máx = %.6f (1 LSB = %.6f) · pico archivo %.4f · pico master %.4f" % (
            np.max(np.abs(y - x)), 1.0 / 32768, np.max(np.abs(x)), np.max(np.abs(y))))
        g = (10.0 ** (TECHO_DB / 20.0)) / (np.max(np.abs(cruda)) + 1e-12)
        off = _db(e_cam[1]) - _db(e_tot[1])                           # campana y octava: misma referencia que el archivo
        off_sw = _db(g)                                                # seco y sala: la ganancia del master (sin signos cambiados)
        print("t(ms)   campana   +octava    seco     sala    archivo   master   (seco−sala)")
        for i in range(0, len(e_tot)):
            c = lambda e, o: ("%7.2f" % (_db(e[i]) - o)) if i < len(e) else "      —"
            print("%5d   %s   %s   %s   %s   %7.2f   %7.2f    %+.1f" % (
                i * 10, c(e_cam, off), c(e_co, off), c(e_seco, off_sw), c(e_wet, off_sw), _db(e_tot[i]),
                _db(F._envelope_rms(y, **vent)[0][i]), _db(e_seco[i]) - _db(e_wet[i])))
        env, pe = F._envelope_rms(serie, ventana_s=VENTANA_ENV, paso_s=0.001)
        w = int(round(VENTANA_ENV / pe))
        print("--- serie: envolvente 20 ms cada 10 ms (dB), + = SUBE")
        for k in (0, 5, 15):
            i0 = int(round(k * T / pe))
            i1 = int(round((k + 1) * T / pe)) - w
            e = env[i0:i1]
            ip = int(np.argmax(e))
            s = e[ip::10]
            d = np.diff(s)
            bad = np.where(d >= 0)[0]
            print("   copia %2d (%d pasos, %d subidas): %s" % (k, len(d), len(bad), " ".join("%.1f%s" % (_db(v), "+" if (j < len(d) and d[j] >= 0) else "") for j, v in enumerate(s))))
            if len(bad):
                print("      subida máx %+.3f dB · en los pasos %s (t = %s ms)" % (
                    max(20 * math.log10(s[j + 1] / s[j]) for j in bad), bad.tolist(), [(ip + j) * 10 for j in bad]))
        return 0
    af_ok = af["ok"]
    print("%s ANTI-FATIGA · %d copias cada %.3f s (%d instancias solapadas) · serie %.2f s" % (
        "✔" if af_ok else "✘", af["n_copias"], af["cadencia_s"], af["instancias_solapadas"], af["duracion_serie_s"]))
    print("    1 RMS por copia: %.2f…%.2f dBFS → desviación %.4f dB (< %.1f) %s" % (
        min(af["rms_db"]), max(af["rms_db"]), af["rms_desviacion_db"], UMBRALES["rms_desviacion_db"],
        "✔" if af["rms_desviacion_db"] < UMBRALES["rms_desviacion_db"] else "✘"))
    print("    2 DC: |media| %.6f (< %.3f) %s" % (af["dc"], UMBRALES["dc"], "✔" if af["dc"] < UMBRALES["dc"] else "✘"))
    print("    3 envolvente 20 ms sin batidos: monótona decreciente en ≥ %.1f %% (peor copia %.1f %% · media %.1f %% · paso %d ms) %s · informativo al paso de 1/5 ms: %s" % (
        UMBRALES["monotona"] * 100, af["monotona_min"] * 100, af["monotona_media"] * 100, af["monotona_paso_ms"],
        "✔" if af["monotona_min"] >= UMBRALES["monotona"] else "✘",
        " / ".join("%s %.1f %%" % (k, v * 100) for k, v in af["monotona_informativa"].items())))
    print("    4 centroide de la serie: %.1f Hz (< %.0f) %s" % (
        af["centroide_hz"], UMBRALES["centroide_hz"], "✔" if af["centroide_hz"] < UMBRALES["centroide_hz"] else "✘"))
    print("    5 pico de la serie: %.2f dBFS (< %.1f) · peor copia %.2f dBFS · recortes %d %s" % (
        af["pico_db"], UMBRALES["pico_db"], max(af["pico_por_copia_db"]), af["recortes"],
        "✔" if af["pico_db"] < UMBRALES["pico_db"] and af["recortes"] == 0 else "✘"))

    # ─── LA HOJA: una pasada + la serie de 16 ───
    import soundfile as sf
    from PIL import Image
    with tempfile.TemporaryDirectory() as d:
        ruta_serie = os.path.join(d, "serie_16.wav")
        sf.write(ruta_serie, serie.astype(np.float32), SR, subtype="FLOAT")
        F.hoja_espectrogramas([RUTA, ruta_serie], HOJA, "El Suspiro del Cristal — una pasada + 16 disparos a la cadencia real (v6.189)", cols=1)
    im = Image.open(HOJA).convert("L")
    h = im.histogram()
    no_blanco = 1.0 - h[255] / float(sum(h))
    hoja_ok = im.size[0] > 0 and no_blanco > 0.05
    print("%s hoja: %s %s · no-blanco %.3f" % ("✔" if hoja_ok else "✘", os.path.relpath(HOJA), im.size, no_blanco))

    with open(FICHA, "w", encoding="utf-8") as f:
        json.dump({"version": "v6.189", "archivo": RUTA, "diseno": {
            "porta_hz": PORTA, "razon": RAZON, "indice": "0.18 + 0.85·exp(−t/0.11)", "octava_db": OCTAVA_DB,
            "soplo": "rosa pasa-banda 600–2400 Hz orden 3, distinto en L y R, pico %s dB" % SOPLO_DB,
            "ataque_s": ATAQUE, "taus_s": [TAU_SOPLO, TAU_CAMPANA], "cuerpo_s": DUR, "techo_dbfs": TECHO_DB,
            "corte_agudos_hz": CORTE_AGUDOS, "sala": SALA},
            "ficha_archivo": ficha_archivo, "cadencia": {"origen": origen, "s": round(T, 4)},
            "espec": ESPEC, "qc": r, "umbrales_anti_fatiga": UMBRALES, "anti_fatiga": af,
            "hoja": {"png": HOJA, "tamano": list(im.size), "no_blanco": round(no_blanco, 4)}}, f, ensure_ascii=False, indent=1)

    todo = qc_ok and af_ok and hoja_ok
    print("VEREDICTO SUSPIRO: %s QC %s · anti-fatiga %s (%d/5) · hoja %s" % (
        "✔" if todo else "✘", "verde" if qc_ok else "ROJO", "verde" if af_ok else "ROJO",
        sum([af["rms_desviacion_db"] < UMBRALES["rms_desviacion_db"], af["dc"] < UMBRALES["dc"],
             af["monotona_min"] >= UMBRALES["monotona"], af["centroide_hz"] < UMBRALES["centroide_hz"],
             af["pico_db"] < UMBRALES["pico_db"] and af["recortes"] == 0]), "ok" if hoja_ok else "EN BLANCO"))
    return 0 if todo else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
