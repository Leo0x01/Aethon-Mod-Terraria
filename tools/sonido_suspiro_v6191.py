#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
sonido_suspiro_v6191.py — EL SUSPIRO DEL CRISTAL, v3: LA CUERDA DE CRISTAL.

LA LETRA: «cambia el sonido de suspiro de cristal» — el TERCER sonido del
arma, distinto de los dos anteriores, y con las mismas obligaciones de la
letra original (v6.189): relajante, no tedioso, para escucharlo en CADA
disparo (cadencia 22 t ≈ 0,37 s). Mismo archivo: SuspiroDisparo.wav.

LOS DOS ANTERIORES (para NO repetirlos):
  · v6.189 — campana FM grave (220 Hz, índice bajo) + soplo rosa 600–2.400 Hz
  · v6.190 — la gota de cristal invertida: sinusoide que CAE 440→330 Hz
    (glissando) + octava exacta + aire rosa 700–2.200 Hz
  Los dos eran UNA campana grave con el tono cayendo. El de hoy no.

EL DISEÑO v6.191 (LA CUERDA DE CRISTAL — un arpa de hielo):
  · UNA CUERDA PULSADA, tono FIJO 300 Hz: 10 armónicos exactos (1/n^1,15)
    cuya caída es más corta cuanto más agudos (τ_n = τ₁/n^1,25): el «pling»
    cristalino del ataque se APAGA en ~70 ms y queda la fundamental redonda
    — sin glissando (el rasgo del v6.190) y sin parciales inarmónicos (el
    batido que hizo caer la monotonía del v6.190 al 63 %)
  · LA QUINTA ABIERTA: una segunda cuerda a 450 Hz (3:2, quinta justa) a
    −9 dB, SOLO armónicos impares (cuerda pulsada en el centro) — el
    «acorde abierto» del arpa: consonante, sin batidos lentos (los parciales
    coinciden exactamente: 3×300 = 2×450 = 900 Hz)
  · VIBRATO TARDÍO: 4,6 Hz, ±0,5 %, entra de 60 a 200 ms — la cuerda CANTA
    al apagarse el brillo (el gesto del vaso de cristal que «suena»)
  · EL ALIENTO CÁLIDO: rosa 300–1.200 Hz a −16 dB (τ 0,07), distinto en L y
    R — un suspiro grave, no un siseo
  · ATAQUE suave de coseno 30 ms · cuerpo 0,42 s · pico −10 dBFS · sin sala
    (la lección del v6.190: cualquier sala empuja la envolvente del cristal)

EL TRUCO DE LA REJILLA: 300 Hz y 450 Hz caben EXACTAS en la ventana de 20 ms
de la puerta (6 y 9 períodos; 882 muestras = 6×147 = 9×98) y en el paso de
10 ms (3 y 4,5 períodos... 441 = 3×147 = 4,5×98 → la señal 300+450 es
periódica cada 294 muestras: 882 = 3×294 ✓). Así la envolvente RMS medida
no ondula con la forma de onda y la monotonía mide la caída real, no el peine.

LAS PUERTAS (las mismas del v6.190, importadas de su script para que no
cambien en silencio): QC del archivo (0,42 s ± 0,03 · pico −13…−8 dBFS ·
ataque ≥ 12 ms · agudos ≤ 2 % · centroides 400–2.500 → 200–2.500 Hz · sin
tono puro sostenido) + ANTI-FATIGA (16 disparos a la cadencia real leída
del .cs · RMS por copia ±0,5 dB · DC < 0,002 · envolvente monótona ≥ 95 %
· centroide de la serie < 2,5 kHz · pico < −9 dBFS sin recortes).

  python3 tools/sonido_suspiro_v6191.py        genera + QC + anti-fatiga + hoja
  python3 tools/sonido_suspiro_v6191.py --qc   solo mide el archivo existente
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
import sonido_suspiro_v6190 as S190          # las puertas del v6.190, sin tocar

SR = F.SR
CS = os.path.join(AQUI, "..", "AethonMod", "Content", "Weapons", "Suspiro", "SuspiroDelCristal.cs")
RUTA = os.path.normpath(os.path.join(AQUI, "..", "AethonMod", "Content", "Sounds", "SuspiroDisparo.wav"))
FICHA = os.path.join(AQUI, "sonido_suspiro_v6191.json")
HOJA = os.path.join(AQUI, "hoja_sonido_suspiro_v6191.png")

# ══════════════════ EL DISEÑO (v6.191: LA CUERDA DE CRISTAL) ══════════════════
DUR = 0.42                      # el cuerpo de la ranura v6.189/v6.190 (pasa todas las puertas)
F0 = 300.0                      # Hz — tono FIJO; 6 períodos por ventana de 20 ms (ver el truco)
EXP_TECHO = 1.15                # amplitud del armónico n: 1/n^1,15 (cuerda pulsada cerca del extremo)
HARMONICOS = 10
TAU1 = 0.17                     # la caída de la fundamental (lenta: domina siempre sobre el aire)
EXP_TAU = 1.25                  # τ_n = TAU1 / n^1,25: el brillo muere en ~70 ms (y así ningún
                                # armónico ≥ 700 Hz dura 0,3 s: la puerta del «tono puro sostenido»
                                # no lo confunde con un pitido — se mide abajo, no se supone)
QUINTA = 1.5                    # 450 Hz — quinta justa (3:2)
QUINTA_DB = -9.0
QUINTA_IMPARES = (1, 3)         # la cuerda de la quinta, pulsada en el centro: solo impares
TAU_QUINTA = 0.12
VIB_HZ, VIB_PROF, VIB_DESDE, VIB_PLENO = 4.6, 0.005, 0.060, 0.200
ATAQUE = 0.030                  # ataque de coseno 30 ms (el QC pide ≥ 12 ms hasta el 90 %)
BANDA, ORDEN_BANDA = (300.0, 1200.0), 3
TAU_AIRE = 0.07
AIRE_DB = -16.0
TECHO_DB = -10.0
CORTE_AGUDOS = 6500.0
N_COPIAS = 16
VENTANA_ENV, PASO_MONOTONA = 0.020, 0.010

# la puerta de calidad del archivo exportado (los mismos límites que el v6.190)
ESPEC = {
    "duracion": round(DUR, 3), "tol_duracion": 0.03,
    "pico_min_db": -13.0, "pico_max_db": -8.0,
    "tono_puro_db": 26.0,
    "max_agudos": 0.02,
    "centroide_inicial": (400, 2500), "centroide_final": (200, 2500),
    "ataque_min_s": 0.012,
    "actos": [(0.0, "cuerda")],
    "descripcion": "El Suspiro del Cristal v3 — la cuerda de cristal (v6.191)",
}
UMBRALES = S190.UMBRALES

_db = S190._db
_normaliza = S190._normaliza
cadencia_del_cs = S190.cadencia_del_cs
anti_fatiga = S190.anti_fatiga


# ══════════════════ LA SÍNTESIS ══════════════════
def fase_del_tono(n):
    """La fase de la fundamental con el vibrato tardío (los armónicos son múltiplos EXACTOS:
    la serie sigue siendo periódica muestra a muestra → ni batidos ni peine en la envolvente)."""
    t = np.arange(n) / SR
    prof = VIB_PROF * np.clip((t - VIB_DESDE) / (VIB_PLENO - VIB_DESDE), 0.0, 1.0)
    f_t = F0 * (1.0 + prof * np.sin(2 * np.pi * VIB_HZ * t))
    return 2 * np.pi * np.cumsum(f_t) / SR, t


def cuerda(n, fase, t, tau1, harmonicos, exp_techo=EXP_TECHO, exp_tau=EXP_TAU):
    """Una cuerda pulsada: armónicos exactos, cada uno con su caída (más corto cuanto más agudo)."""
    y = np.zeros(n)
    for k in harmonicos:
        y += (1.0 / k ** exp_techo) * np.sin(k * fase) * np.exp(-t / (tau1 / k ** exp_tau))
    return y


def componentes():
    """Las voces por separado (para la autopsia): cuerda, quinta, cuerpo, aire."""
    fr = F.Forja(DUR, semilla=6191)
    n, rng = fr.n, fr.rng
    fase, t = fase_del_tono(n)
    ataque = 0.5 - 0.5 * np.cos(np.pi * np.clip(t / ATAQUE, 0.0, 1.0))
    principal = cuerda(n, fase, t, TAU1, range(1, HARMONICOS + 1)) * ataque
    quinta = cuerda(n, QUINTA * fase, t, TAU_QUINTA, QUINTA_IMPARES) * ataque * 10.0 ** (QUINTA_DB / 20.0)
    aire = np.stack([
        _normaliza(F.pasa_banda(F.ruido_rosa(n, rng), BANDA[0], BANDA[1], ORDEN_BANDA)) * F.golpe(n, TAU_AIRE, 0.0)
        for _ in range(2)
    ], axis=1) * (ataque[:, None] * 10.0 ** (AIRE_DB / 20.0))
    return principal, quinta, principal + quinta, aire


def suspiro():
    """El cuerpo (0,42 s, estéreo crudo) — pico 0,42 para que el limitador suave del master
    (rodilla 0,7) JAMÁS toque el ataque."""
    _, _, cuerpo, aire = componentes()
    fr = F.Forja(DUR, semilla=6191)
    fr.mezclar(cuerpo, 0.0, 1.0, 0.0, "cuerda")
    fr.mezclar(aire, 0.0, 1.0)
    for c in range(2):
        fr.buf[:, c] = F.pasa_bajos(fr.buf[:, c], CORTE_AGUDOS, 2)
    fr.buf *= 0.42 / (np.max(np.abs(fr.buf)) + 1e-12)
    return fr


# ══════════════════ LA PUERTA DEL TIMBRE (que NO sea otra vez los dos anteriores) ══════════════════
def puerta_timbre(x):
    """El v6.191 debe ser OTRO sonido: se mide contra los dos anteriores.
      1. sin glissando: la frecuencia instantánea de la fundamental (medida en los cruces por
         cero de la fundamental aislada por pasa-banda ±3 %) no se mueve más de ±1 % (el v6.190
         caía 25 %: 440→330)
      2. con brillo que se apaga: la cresta espectral (energía ≥ 600 Hz / total) del primer
         tercio al último debe caer ≥ 12 dB (el «pling» → «ooo»; el v6.190 era una sinusoide
         con UNA octava fija)
      3. sin parciales inarmónicos sostenidos: toda línea ≥ −50 dBFS que dure > 0,15 s está a
         ≤ 1 % de un armónico exacto de 300 o 450 Hz
    Devuelve (ok, medidas)."""
    m = x.mean(axis=1)
    n = len(m)
    # 1. la fundamental aislada: pasa-banda estrecho y cruces por cero ascendentes
    b = F.pasa_banda(m, F0 * 0.94, F0 * 1.06, 4)
        # solo donde la fundamental vive (por encima de −40 dB de su pico)
    env, paso = F._envelope_rms(b, ventana_s=0.005, paso_s=0.001)
    vivo = np.where(env > 0.01 * env.max())[0]
    ip = int(round(paso * SR))
    seg = b[vivo[0] * ip: vivo[-1] * ip]
    cruces = np.where((seg[:-1] < 0) & (seg[1:] >= 0))[0]
    periodos = np.diff(cruces) / float(SR)
    f_inst = 1.0 / periodos[1:-1]                   # se tiran los dos de los bordes (el filtro)
    desvio = float(np.max(np.abs(f_inst / F0 - 1.0)))
    # 2. la cresta espectral por tercios
    f = np.fft.rfftfreq(n, 1.0 / SR)
    def cresta(tramo):
        X = np.abs(np.fft.rfft(tramo * np.hanning(len(tramo)))) ** 2
        ff = np.fft.rfftfreq(len(tramo), 1.0 / SR)
        return 10.0 * math.log10((X[ff >= 600.0].sum() + 1e-20) / (X.sum() + 1e-20))
    ter = n // 3
    c0, c2 = cresta(m[:ter]), cresta(m[2 * ter:])
    caida = c0 - c2
    # 3. líneas sostenidas: espectrograma, la mayor línea ≥ 700 Hz en el último medio segundo
    S = F._espectrograma(x)
    fe = np.fft.rfftfreq(F.WIN, 1.0 / SR)
    db = 20.0 * np.log10(S + 1e-9)
    df = fe[1] - fe[0]
    harm = np.concatenate([np.arange(1, 30) * F0, np.arange(1, 30) * F0 * QUINTA])
    malas = 0
    peor = None
    for i in range(len(db)):
        fila = db[i].copy()
        fila[fe < 150.0] = -99.0
        bmax = int(np.argmax(fila))
        if fila[bmax] < -50.0:
            continue
        dist = float(np.min(np.abs(harm - fe[bmax])))
        rel = dist / fe[bmax]
        if rel > 0.01:
            malas += 1
            peor = (round(float(fe[bmax]), 1), round(rel * 100, 2))
    res = {"desvio_tono_pct": round(desvio * 100, 3), "caida_brillo_db": round(caida, 2),
           "brillo_inicial_db": round(c0, 2), "brillo_final_db": round(c2, 2),
           "frames_no_armonicos": malas, "peor_no_armonico": peor,
           "nota_hz": round(float(np.median(f_inst)), 2)}
    ok = desvio <= 0.01 and caida >= 12.0 and malas == 0
    return ok, res


# ══════════════════ MAIN ══════════════════
def main(argv):
    solo_qc = "--qc" in argv
    T, origen = cadencia_del_cs()
    print("CADENCIA (leída de SuspiroDelCristal.cs): %s → %.4f s entre disparos" % (origen, T))
    # la rejilla de la puerta, con los números: 300 y 450 Hz caben exactas en ventana y paso
    w, p = int(round(VENTANA_ENV * SR)), int(round(PASO_MONOTONA * SR))
    assert abs(w * F0 / SR - round(w * F0 / SR)) < 1e-9 and abs(w * F0 * QUINTA / SR - round(w * F0 * QUINTA / SR)) < 1e-9, (
        "la ventana de %d muestras no lleva períodos exactos de %.0f y %.0f Hz" % (w, F0, F0 * QUINTA))
    print("rejilla: ventana %d muestras = %.2f períodos de %.0f Hz = %.2f de %.0f Hz · paso %d muestras" % (
        w, w * F0 / SR, F0, w * F0 * QUINTA / SR, F0 * QUINTA, p))
    if not solo_qc:
        fr = suspiro()
        cruda = fr.buf.copy()
        pico_crudo = float(np.max(np.abs(cruda)))
        assert pico_crudo < 0.7, "el limitador suave del master tocaría el ataque (pico crudo %.3f)" % pico_crudo
        ficha_archivo = F.exportar(cruda, RUTA, techo_db=TECHO_DB, fundido_out=0.06)
        ficha_archivo["marcas"] = list(fr.marcas)
        print("archivo: %s · %d bytes · %.3f s · pico crudo %.3f (limitador quieto)" % (
            RUTA, ficha_archivo["bytes"], ficha_archivo["duracion"], pico_crudo))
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

    x = F.decodificar(RUTA)

    # ─── LA PUERTA DEL TIMBRE: que no sea otra vez la campana ───
    tim_ok, tim = puerta_timbre(x)
    print("%s TIMBRE (distinto de v6.189/v6.190) · tono medido %.1f Hz (desvío máx %.2f %% ≤ 1 %%) · brillo ≥ 600 Hz %.1f → %.1f dBFS (cae %.1f dB ≥ 12) · líneas no armónicas sostenidas %d" % (
        "✔" if tim_ok else "✘", tim["nota_hz"], tim["desvio_tono_pct"], tim["brillo_inicial_db"], tim["brillo_final_db"],
        tim["caida_brillo_db"], tim["frames_no_armonicos"]))
    if tim["peor_no_armonico"]:
        print("    peor: %.1f Hz, %.2f %% fuera del armónico" % tim["peor_no_armonico"])

    # ─── LA PUERTA ANTI-FATIGA sobre el archivo real ───
    serie, af = anti_fatiga(x, T)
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

    if "--diag" in argv:
        # AUTOPSÍA: dónde deja la envolvente de bajar (principal · +quinta · seco · archivo)
        principal, quinta, _, _ = componentes()
        fr = suspiro()
        vent = dict(ventana_s=VENTANA_ENV, paso_s=0.010)
        e_p = F._envelope_rms(principal, **vent)[0]
        e_pq = F._envelope_rms(principal + quinta, **vent)[0]
        e_tot = F._envelope_rms(x, **vent)[0]
        off = _db(e_p[1]) - _db(e_tot[1])
        print("t(ms)   principal  +quinta   archivo   (dB, misma referencia)")
        for i in range(0, len(e_tot)):
            print("%5d   %7.2f   %7.2f   %7.2f" % (i * 10, _db(e_p[i]) - off, _db(e_pq[i]) - off, _db(e_tot[i])))
        env, pe = F._envelope_rms(serie, ventana_s=VENTANA_ENV, paso_s=0.001)
        w2 = int(round(VENTANA_ENV / pe))
        print("--- serie: envolvente 20 ms cada 10 ms (dB), + = SUBE")
        for k in (0, 5, 15):
            i0 = int(round(k * T / pe))
            i1 = int(round((k + 1) * T / pe)) - w2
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

    # ─── LA HOJA: una pasada + la serie de 16 ───
    import soundfile as sf
    from PIL import Image
    with tempfile.TemporaryDirectory() as d:
        ruta_serie = os.path.join(d, "serie_16.wav")
        sf.write(ruta_serie, serie.astype(np.float32), SR, subtype="FLOAT")
        F.hoja_espectrogramas([RUTA, ruta_serie], HOJA, "El Suspiro del Cristal v3 (cuerda de cristal: 300 Hz + quinta, brillo que se apaga) — una pasada + 16 disparos a la cadencia real (v6.191)", cols=1)
    im = Image.open(HOJA).convert("L")
    h = im.histogram()
    no_blanco = 1.0 - h[255] / float(sum(h))
    hoja_ok = im.size[0] > 0 and no_blanco > 0.05
    print("%s hoja: %s %s · no-blanco %.3f" % ("✔" if hoja_ok else "✘", os.path.relpath(HOJA), im.size, no_blanco))

    with open(FICHA, "w", encoding="utf-8") as f:
        json.dump({"version": "v6.191", "archivo": RUTA, "diseno": {
            "tipo": "cuerda de cristal (arpa de hielo)", "f0_hz": F0, "exp_techo": EXP_TECHO, "harmonicos": HARMONICOS,
            "tau1_s": TAU1, "exp_tau": EXP_TAU, "quinta": {"ratio": QUINTA, "hz": F0 * QUINTA, "db": QUINTA_DB, "armonicos": list(QUINTA_IMPARES), "tau1_s": TAU_QUINTA},
            "vibrato": {"hz": VIB_HZ, "profundidad": VIB_PROF, "desde_s": VIB_DESDE, "pleno_s": VIB_PLENO},
            "aire": "rosa pasa-banda 300–1200 Hz orden 3, distinto en L y R, pico %s dB" % AIRE_DB,
            "ataque_s": ATAQUE, "tau_aire_s": TAU_AIRE, "cuerpo_s": DUR, "techo_dbfs": TECHO_DB,
            "corte_agudos_hz": CORTE_AGUDOS, "sala": "sin sala"},
            "ficha_archivo": ficha_archivo, "cadencia": {"origen": origen, "s": round(T, 4)},
            "espec": ESPEC, "qc": r, "timbre": tim, "umbrales_anti_fatiga": UMBRALES, "anti_fatiga": af,
            "hoja": {"png": HOJA, "tamano": list(im.size), "no_blanco": round(no_blanco, 4)}}, f, ensure_ascii=False, indent=1)

    todo = qc_ok and tim_ok and af_ok and hoja_ok
    print("VEREDICTO SUSPIRO: %s QC %s · timbre %s · anti-fatiga %s (%d/5) · hoja %s" % (
        "✔" if todo else "✘", "verde" if qc_ok else "ROJO", "verde" if tim_ok else "ROJO",
        "verde" if af_ok else "ROJO",
        sum([af["rms_desviacion_db"] < UMBRALES["rms_desviacion_db"], af["dc"] < UMBRALES["dc"],
             af["monotona_min"] >= UMBRALES["monotona"], af["centroide_hz"] < UMBRALES["centroide_hz"],
             af["pico_db"] < UMBRALES["pico_db"] and af["recortes"] == 0]), "ok" if hoja_ok else "EN BLANCO"))
    return 0 if todo else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
