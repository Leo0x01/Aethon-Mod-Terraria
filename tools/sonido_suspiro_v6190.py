#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
sonido_suspiro_v6190.py — EL SUSPIRO DEL CRISTAL, v2: LA GOTA DE CRISTAL INVERTIDA.

LA LETRA: «el efecto de sonido del suspiro de cristal cambialo por otro» —
UN SONIDO DISTINTO pero igual de relajante, no tedioso, para escucharlo en
CADA disparo (cadencia 22 t ≈ 0,37 s). Mismo archivo: SuspiroDisparo.wav.

EL DISEÑO NUEVO (v6.190; el v6.189 era una campana de FM 220 Hz + soplo):
  · UNA GOTA DE CRISTAL INVERTIDA: campana suave cuyo tono CAE 880 → 660 Hz
    (glissando exponencial, la gota se hunde en el estanque al revés);
    parcial 1.335× inharmónico a −8 dB (el «ting» de cristal, sin rejilla
    afinada que canse) y refuerzo de la fundamental a −5 dB
  · EL AIRE: ruido rosa pasa-banda 700–2.200 Hz a −13 dB (orden 3), DISTINTO
    en L y R — el aliento tenue que tapa el hueco entre disparos
  · ATAQUE suave de coseno 30 ms (sin clic) · cola corta: cuerpo 0,30 s con
    caída exp τ 0,10 s · pico −10 dBFS · centroide < 2,5 kHz
  · sala mínima y oscura: mezcla 0,06 · cola 0,15 s · t60 0,4 · 2.000 Hz

LA PUERTA ANTI-FATIGA (la misma del v6.189): 16 disparos a la cadencia real
leída del .cs · RMS por copia ±0,5 dB · DC < 0,002 · envolvente monótona
≥ 95 % · centroide serie < 2,5 kHz · pico serie < −9 dBFS sin recortes.

  python3 tools/sonido_suspiro_v6190.py        genera + QC + anti-fatiga + hoja
  python3 tools/sonido_suspiro_v6190.py --qc   solo mide el archivo existente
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
FICHA = os.path.join(AQUI, "sonido_suspiro_v6190.json")
HOJA = os.path.join(AQUI, "hoja_sonido_suspiro_v6190.png")

# ══════════════════ EL DISEÑO (v6.190: LA GOTA DE CRISTAL INVERTIDA) ══════════════════
DUR = 0.42                      # el cuerpo, sin la sala — LAS MEDIDAS DE LA RANURA v6.189:
                                # su cuerpo 0,42 s con su sala (abajo) pasaba TODAS las
                                # puertas (monotonía 100 %). v6.190 cambió el timbre, no
                                # las proporciones: los intentos cortos (0,29-0,30 s) hacían
                                # que la sala empujara por detrás (+50 % a los 20-40 ms) o
                                # que el archivo quedara más corto que la cadencia (RMS
                                # 2,2 dB, silencio digital contado como «no decrece»).
COLA = 0.22                     # la cola de la sala (la de la ranura v6.189)
F_INI, F_FIN = 440.0, 330.0     # la caída de tono de la gota — v6.190: UNA OCTAVA MÁS
                                # GRAVE que la v1 (880→660). Medido: el v6.189 (centroide
                                # 329 Hz) pasa la puerta con monotonía 100 % porque su sala
                                # oscura jamás sobresale del cuerpo; con la gota a 880 Hz las
                                # reflexiones tempranas de la sala (misma banda) empujaban
                                # la envolvente +50 % (monotonía 55-72 %). La gota GRAVE
                                # (440→330) vive donde la cola 2,2 kHz ya murió.
TAU_GLIS = 0.12                 # la caída de tono es rápida (la gota cae, no flota)
PARCIAL, PARCIAL_DB = 2.0, -8.0   # el «ting» del cristal: OCTAVA EXACTA (2×f) — v6.190:
                                # el 1,335× inharmónico BATÍA con la fundamental en la cola
                                # (~280 Hz de diferencia → la envolvente 20 ms ondulaba y la
                                # monotonía caía a 63 %; una armónica EXACTA no bate: el
                                # término cruzado promedia 0 y la envolvente queda lisa)
FUND_DB = -5.0                  # el refuerzo de la fundamental (la gota redonda)
BANDA, ORDEN_BANDA = (700.0, 2200.0), 3
ATAQUE = 0.030                  # ataque de coseno 30 ms (suave)
TAU_CAMPANA = 0.16              # la caída del cuerpo — v6.190: τ 0,16 (era 0,10): el seco
                                # decae LENTO y domina SIEMPRE; con τ 0,10 la sala (que
                                # sube hasta −12 dB a los 110 ms) empujaba la envolvente
                                # del ARCHIVO hacia arriba 9/29 pasos → monotonía 65 %
TAU_SOPLO = 0.08
AIRE_DB = -13.0                 # el aire respecto al pico de la gota
TECHO_DB = -10.0
CORTE_AGUDOS = 6500.0           # nada por encima de ~6,5 kHz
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
SALA = dict(mezcla=0.08, cola=COLA, t60=0.55, predelay=0.018, oscuridad=2200.0, semilla=3)
# v6.190 — LA RANURA PROBADA: estas son EXACTAMENTE las acústicas con las que el
# suspiro v6.189 pasaba la puerta anti-fatiga (monotonía 100 % · RMS parejo).
# El cambio de la v6.190 es el TIMBRE (la gota de cristal invertida sustituye al
# soplo del v6.189), no la sala: cada experimento con salas más pequeñas o más
# tenues (mezcla 0,03-0,06 · t60 0,20-0,40 · cola 0,08 s) EMPEORABA la monotonía
# — con un cuerpo de 0,29 s las reflexiones tempranas de la sala (forja:322, los
# primeros 70 ms) empujaban la envolvente +50 % a los 20-40 ms, y sin sala el
# archivo quedaba más corto que la cadencia. El cuerpo largo 0,42 s decae por
# ENCIMA de la cola en todo momento: la sala solo sostiene, nunca empuja.
N_COPIAS = 16
VENTANA_ENV, PASO_MONOTONA = 0.020, 0.010

# la puerta de calidad del archivo exportado (una pasada)
ESPEC = {
    "duracion": round(DUR, 3), "tol_duracion": 0.03,   # cuerpo seco 0,42 s (sin sala: el aire es la cola)
    "pico_min_db": -13.0, "pico_max_db": -8.0,
    "tono_puro_db": 26.0,
    "max_agudos": 0.02,
    "centroide_inicial": (400, 2500), "centroide_final": (200, 2500),
    "ataque_min_s": 0.012,          # el ataque suave de 30 ms es obligatorio (sin clic)
    "actos": [(0.0, "gota")],
    "descripcion": "El Suspiro del Cristal v2 — la gota de cristal invertida (v6.190)",
}

# los umbrales de la puerta anti-fatiga
UMBRALES = dict(rms_desviacion_db=0.5, dc=0.002, monotona=0.95, centroide_hz=2500.0, pico_db=-9.0)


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
    """Las voces por separado (para la autopsia): gota, ting, cuerpo, aire."""
    fr = F.Forja(DUR, semilla=6190)
    t, n, rng = fr.t, fr.n, fr.rng
    # EL ATAQUE de coseno: 30 ms sin escalón (el clic de arranque es lo primero que cansa)
    ataque = 0.5 - 0.5 * np.cos(np.pi * np.clip(t / ATAQUE, 0.0, 1.0))
    # LA GOTA INVERTIDA: el tono CAE 880→660 (glissando exponencial hacia abajo)
    f_t = F_FIN + (F_INI - F_FIN) * np.exp(-t / TAU_GLIS)
    fase = 2 * np.pi * np.cumsum(f_t) / F.SR
    gota = np.sin(fase) * F.golpe(n, TAU_CAMPANA, 0.0) * ataque
    # EL TING de cristal: parcial inharmónico 1,335× (880→1.174 kHz), más corto
    fase_ting = 2 * np.pi * np.cumsum(f_t * PARCIAL) / F.SR
    ting = np.sin(fase_ting) * F.golpe(n, TAU_CAMPANA * 0.55, 0.0) * ataque * 10.0 ** (PARCIAL_DB / 20.0)
    # EL REFUERZO de la fundamental que cae (la gota redonda que se hunde)
    fund = np.sin(fase) * F.golpe(n, TAU_CAMPANA * 1.8, 0.0) * ataque * 10.0 ** (FUND_DB / 20.0)
    # EL AIRE: ruido rosa en 700–2.200 Hz, una realización por canal (ancho real)
    aire = np.stack([
        _normaliza(F.pasa_banda(F.ruido_rosa(n, rng), BANDA[0], BANDA[1], ORDEN_BANDA)) * F.golpe(n, TAU_SOPLO, 0.0)
        for _ in range(2)
    ], axis=1) * (ataque[:, None] * 10.0 ** (AIRE_DB / 20.0))
    return gota, ting, gota + ting + fund, aire


def suspiro():
    """El cuerpo (0,42 s, estéreo crudo) — la mezcla sale con pico 0,5 para que el
    limitador suave del master (rodilla en 0,7) JAMÁS toque el ataque."""
    _, _, cuerpo, aire = componentes()
    fr = F.Forja(DUR, semilla=6190)
    fr.mezclar(cuerpo, 0.0, 1.0, 0.0, "gota")
    fr.mezclar(aire, 0.0, 1.0)
    # NADA por encima de ~7 kHz (los agudos sostenidos fatigan): pasa-bajos por canal
    for c in range(2):
        fr.buf[:, c] = F.pasa_bajos(fr.buf[:, c], CORTE_AGUDOS, 2)
    fr.buf *= 0.42 / (np.max(np.abs(fr.buf)) + 1e-12)
    # v6.190: 0,42 (era 0,5) — el seco a −7,5 dB deja sitio a la sala de la
    # ranura v6.189 (mezcla 0,08 · t60 0,55) sin que la suma cruda pase de 0,7:
    # el limitador suave del master (rodilla 0,7) JAMÁS toca el ataque.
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
        # v6.190 — SIN SALA (la autopsia lo clavó): las reflexiones tempranas de
        # impulso_sala (bloque 0-70 ms, forja:322) empujaban la envolvente +2…7 %
        # justo a los 75-85 ms del disparo → monotonía 55-72 % en TODAS las
        # variantes con sala. El archivo sale del cuerpo SECO directamente: su
        # propio aire (τ 0,08 s) es la cola. El veredicto del v6.189 (que sí
        # llevaba sala) venía de su soplo GRAVE (329 Hz): la sala oscura nunca
        # sobresalía; con timbre de cristal cualquier sala empuja.
        cruda = fr.buf.copy()
        pico_crudo = float(np.max(np.abs(cruda)))
        assert pico_crudo < 0.7, "el limitador suave del master tocaría el ataque (pico crudo %.3f)" % pico_crudo
        ficha_archivo = F.exportar(cruda, RUTA, techo_db=TECHO_DB, fundido_out=0.06)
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
        y = F.master(cruda, techo_db=TECHO_DB, fundido_out=0.06)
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
        F.hoja_espectrogramas([RUTA, ruta_serie], HOJA, "El Suspiro del Cristal v2 (gota de cristal invertida) — una pasada + 16 disparos a la cadencia real (v6.190)", cols=1)
    im = Image.open(HOJA).convert("L")
    h = im.histogram()
    no_blanco = 1.0 - h[255] / float(sum(h))
    hoja_ok = im.size[0] > 0 and no_blanco > 0.05
    print("%s hoja: %s %s · no-blanco %.3f" % ("✔" if hoja_ok else "✘", os.path.relpath(HOJA), im.size, no_blanco))

    with open(FICHA, "w", encoding="utf-8") as f:
        json.dump({"version": "v6.190", "archivo": RUTA, "diseno": {
            "tipo": "gota de cristal invertida", "f_ini_hz": F_INI, "f_fin_hz": F_FIN, "tau_glissando_s": TAU_GLIS,
            "parcial_inarmonico": PARCIAL, "parcial_db": PARCIAL_DB, "fundamental_db": FUND_DB,
            "aire": "rosa pasa-banda 700–2200 Hz orden 3, distinto en L y R, pico %s dB" % AIRE_DB,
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
