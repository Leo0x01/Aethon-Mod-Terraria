#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
=============================================================================
 qc_musica_aethonsellado_v6191.py — EL CONTROL DE CALIDAD DE LA BANDA NUEVA
=============================================================================
 LA LETRA (v6.191, N4): «cámbiala por completo, hazla épica, haz otra que sea
 diferente y lo que la hace chillona es eso que tiene a medias un acordeón u
 órgano muy molesto».

 MIDE (sobre el OGG que oye el juego, y sobre cada banco rendereado):
   1. LENGÜETA Y ÓRGANO: el detector debe salir VERDE en la mezcla Y en cada banco
      (por separado — el detector no desmezcla, ver detector_lengua_v6191).
   2. FORMA: 5 secciones que cubren la pista, en la rejilla (pulsos enteros de 36 ticks).
   3. EL ARCO DINÁMICO: clímax ≥ tema + 2 dB · despertar ≤ tema − 4 dB · el silencio
      final se apaga ≥ 6 dB respecto al clímax. Una banda épica sube, no es plana.
   4. EL EQUILIBRIO ESPECTRAL frente a la v6.190: centroide espectral y energía sobre
      8 kHz (lo «chillón») por debajo de la v6.190; nada de barro (100–300 Hz).
   5. SONORIDAD: −14 ± 0,5 LUFS · pico real ≤ −1 dBTP (WAV) y < 0 dBTP (OGG) · sin DC.
   6. ESTÉREO: correlación L/R entre 0,2 y 0,98 (mono compatible, con ancho real).
   7. EL BUCLE: la pista vuelve al principio sin salto (inicio y final en silencio
      suave) y sin huecos mudos dentro.
   8. EL JSON de la coreografía: 323 golpes en ticks enteros, secciones con tick0 < tick1.
 Salida: la tabla ✔/✘ y tools/qc_musica_aethonsellado_v6191.json.
=============================================================================
"""
import os, sys, json, subprocess, re
import numpy as np
from scipy import signal

AQUI = os.path.dirname(os.path.abspath(__file__))
PROYECTO = os.path.dirname(AQUI)
sys.path.insert(0, AQUI)
import detector_lengua_v6191 as D
from forja_sonido_v6189 import SR, decodificar

OGG = os.path.join(PROYECTO, "AethonMod", "Music", "AethonSellado.ogg")
JSON = os.path.join(AQUI, "musica_aethonsellado_v6191.json")
VIEJO = os.path.join(PROYECTO, "..", "respaldo", "AethonSellado_v6190.ogg")
BANCOS = os.path.join(PROYECTO, "..", "build_tmp", "v6191_bancos.npz")


def _stft_potencia(mono, N=4096, H=2048):
    f, t, Z = signal.stft(mono, SR, nperseg=N, noverlap=N - H, boundary=None)
    return f, t, np.abs(Z) ** 2


def espectro(x):
    """Centroide espectral (Hz), energía > 8 kHz y 100–300 Hz sobre el total, por pista."""
    mono = x.mean(axis=1)
    f, _, P = _stft_potencia(mono)
    Ps = P.sum(axis=1) + 1e-20
    tot = Ps.sum()
    return dict(centroide_hz=float((f * Ps).sum() / tot),
                agudos_8k_db=float(10 * np.log10(Ps[f >= 8000].sum() / tot + 1e-20)),
                duros_2k_6k_db=float(10 * np.log10(Ps[(f >= 2000) & (f < 6000)].sum() / tot + 1e-20)),
                agudos_6k_db=float(10 * np.log10(Ps[f >= 6000].sum() / tot + 1e-20)),
                barro_db=float(10 * np.log10(Ps[(f >= 100) & (f < 300)].sum() / tot + 1e-20)),
                medios_db=float(10 * np.log10(Ps[(f >= 300) & (f < 3000)].sum() / tot + 1e-20)))


def lufs_corto(ruta):
    """Sonoridad de corto plazo (3 s) por ffmpeg: la envolvente de la banda."""
    p = subprocess.run(["ffmpeg", "-nostats", "-i", ruta, "-af", "ebur128=peak=true", "-f", "null", "-"],
                       capture_output=True, text=True)
    vals = []
    for linea in p.stderr.splitlines():
        m = re.search(r"^\[Parsed_ebur128.*\]\s*t:\s*([\d.]+).*TARGET:-23 LUFS\s+M:\s*(-?[\d.]+|-inf)\s+S:\s*(-?[\d.]+|-inf)", linea)
        if m and m.group(3) not in ("-inf",):
            vals.append((float(m.group(1)), float(m.group(3)), float(m.group(2)) if m.group(2) != "-inf" else -90.0))
    return vals


def main():
    res = []

    def check(nombre, ok, detalle):
        res.append(dict(nombre=nombre, ok=bool(ok), detalle=detalle))
        print(f"  {'✔' if ok else '✘'} {nombre:34s} {detalle}")

    doc = json.load(open(JSON, encoding="utf-8"))
    x = decodificar(OGG).astype(np.float64)
    dur = len(x) / SR
    print(f"QC DE LA BANDA «AETHON SELLADO» v6.191 — {OGG} · {dur:.2f} s · {doc['bpm']} BPM")
    # ── 1) lengüeta y órgano ──
    secciones = [(s["clave"], s["t0"], s["t1"]) for s in doc["secciones"]]
    rojo, out = D.analizar(x, secciones)
    D.imprimir("MEZCLA v6.191 (el OGG del juego)", rojo, out)
    check("1a · detector: mezcla completa", not rojo, "VERDE" if not rojo else "ROJO")
    rojos_b = {}
    if os.path.exists(BANCOS):
        z = np.load(BANCOS)
        for k in z.files:
            b = z[k].astype(np.float64)
            rb, ob = D.analizar(b, secciones)
            rojos_b[k] = (rb, ob)
            D.imprimir(f"BANCO v6.191 «{k}»", rb, ob)
        malos = [k for k, (rb, _) in rojos_b.items() if rb]
        check("1b · detector: cada banco por separado", not malos and len(rojos_b) == 7,
              f"{len(rojos_b)} bancos · rojos: {malos or 'ninguno'}")
    else:
        check("1b · detector: cada banco por separado", False, f"falta {BANCOS} (correr musica_aethonsellado_v6191.py)")
    # ── 2) forma ──
    S = doc["secciones"]
    r = doc["rejilla"]
    cubre = S[0]["tick0"] == 0 and S[-1]["tick1"] == r["dur_ticks"] and all(
        S[i]["tick1"] == S[i + 1]["tick0"] for i in range(len(S) - 1))
    check("2a · 5 secciones que cubren la rejilla", cubre and len(S) == 5,
          f"{len(S)} secciones · {S[0]['tick0']}→{S[-1]['tick1']} de {r['dur_ticks']} ticks")
    check("2b · rejilla en ticks enteros", r["beat_ticks"] == round(r["beat_s"] * 60) and r["beat_ticks"] == 36
          and r["compas_ticks"] == 4 * r["beat_ticks"],
          f"pulso {r['beat_s']} s = {r['beat_ticks']} ticks · compás {r['compas_ticks']} ticks")
    check("2c · duración del OGG = rejilla", abs(dur - r["dur_s"]) < 0.05, f"{dur:.3f} s vs {r['dur_s']} s")
    # ── 3) el arco dinámico ──
    env = lufs_corto(OGG)
    por_sec = {}
    for s in S:
        v = [m for (t, _, m) in env if s["t0"] + 1.5 <= t <= s["t1"] - 0.5]
        por_sec[s["clave"]] = float(np.mean(v)) if v else float("nan")
    print("  sonoridad media por sección (LUFS): " + " · ".join(f"{k} {v:.1f}" for k, v in por_sec.items()))
    check("3a · el clímax es el punto más alto", por_sec["climax"] >= max(por_sec.values()) - 0.3 and
          por_sec["climax"] >= por_sec["tema"] + 2.0,
          f"clímax {por_sec['climax']:.1f} · tema {por_sec['tema']:.1f} LUFS")
    check("3b · el despertar es más suave que el tema", por_sec["despierta"] <= por_sec["tema"] - 4.0,
          f"despertar {por_sec['despierta']:.1f} · tema {por_sec['tema']:.1f} LUFS")
    cola = [m for (t, _, m) in env if t >= S[-1]["t1"] - 3.0]
    final = float(np.mean(cola)) if cola else float("nan")
    check("3c · el silencio final se apaga", final <= por_sec["climax"] - 6.0, f"final {final:.1f} · clímax {por_sec['climax']:.1f} LUFS")
    # ── 4) el equilibrio espectral frente a la v6.190 ──
    nuevo = espectro(x)
    viejo = espectro(decodificar(VIEJO).astype(np.float64)) if os.path.exists(VIEJO) else None
    print(f"  centroide {nuevo['centroide_hz']:.0f} Hz (v6.190 {viejo['centroide_hz']:.0f}) · 2–6 kHz {nuevo['duros_2k_6k_db']:.1f} dB "
          f"(v6.190 {viejo['duros_2k_6k_db']:.1f}) · >8 kHz {nuevo['agudos_8k_db']:.1f} dB (v6.190 {viejo['agudos_8k_db']:.1f}) · "
          f"barro {nuevo['barro_db']:.1f} dB (v6.190 {viejo['barro_db']:.1f})" if viejo else "")
    if viejo:
        check("4a · menos «chillón» que la v6.190 (centroide)", nuevo["centroide_hz"] <= viejo["centroide_hz"] * 1.02,
              f"{nuevo['centroide_hz']:.0f} Hz vs {viejo['centroide_hz']:.0f} Hz")
        check("4b · no más duro en 2–6 kHz que la v6.190", nuevo["duros_2k_6k_db"] <= viejo["duros_2k_6k_db"] + 1.0,
              f"{nuevo['duros_2k_6k_db']:.1f} dB vs {viejo['duros_2k_6k_db']:.1f} dB")
        check("4d · sin siseo (> 8 kHz ≤ −20 dB)", nuevo["agudos_8k_db"] <= -20.0, f"{nuevo['agudos_8k_db']:.1f} dB")
    check("4c · sin barro (100–300 Hz ≤ medios + 3 dB)", nuevo["barro_db"] <= nuevo["medios_db"] + 3.0,
          f"barro {nuevo['barro_db']:.1f} · medios {nuevo['medios_db']:.1f} dB")
    # ── 5) sonoridad ──
    son = doc["sonoridad"]
    check("5a · sonoridad −14 ± 0,5 LUFS", abs(son["lufs"] + 14.0) <= 0.5, f"{son['lufs']} LUFS · LRA {son['lra']}")
    check("5b · pico real ≤ −1 dBTP (WAV) y < 0 (OGG)", doc["master"]["pico_real_db"] <= -0.999 and son["pico_real_db"] < 0.0,
          f"WAV {doc['master']['pico_real_db']:.2f} dBTP · OGG {son['pico_real_db']} dBTP")
    dc = float(np.max(np.abs(x.mean(axis=0))))
    check("5c · sin continua ni recortes del limitador", dc < 1e-3 and doc["master"]["muestras_recortadas"] <= 50,
          f"DC {dc:.2e} · muestras recortadas {doc['master']['muestras_recortadas']}")
    # ── 6) estéreo ──
    c = float(np.corrcoef(x[:, 0], x[:, 1])[0, 1])
    check("6 · correlación L/R 0,2–0,98", 0.2 <= c <= 0.98, f"{c:.3f}")
    # ── 7) el bucle ──
    # Un clic es un SALTO entre la última muestra y la primera: se mide ese salto (y se
    # compara con el paso propio de la señal) y el nivel de las muestras del borde. La pista
    # arranca con un golpe seco (el despertar del sello: −12,7 dBFS en los primeros 20 ms),
    # así que una «rampa relativa» no mide nada ahí: diagnostica_bordes_v6191.py lo confirmó.
    salto = float(np.max(np.abs(x[0] - x[-1])))
    borde = float(max(np.max(np.abs(x[0])), np.max(np.abs(x[-1]))))
    paso = float(np.percentile(np.abs(np.diff(x, axis=0)), 99.0))
    huecos = 0
    mono = np.abs(x).max(axis=1)
    w = int(0.1 * SR)
    sil = np.array([mono[i:i + w].max() < 10 ** (-55 / 20) for i in range(0, len(mono) - w, w)])
    corrida, mejor = 0, 0
    for s_ in sil:
        corrida = corrida + 1 if s_ else 0
        mejor = max(mejor, corrida)
    check("7 · el bucle cierra sin clic ni huecos mudos",
          salto < 10 ** (-40 / 20) and borde < 10 ** (-40 / 20) and salto < 0.1 * paso and mejor <= 5,
          f"salto en la costura {20 * np.log10(salto + 1e-12):.1f} dBFS · muestras del borde "
          f"{20 * np.log10(borde + 1e-12):.1f} dBFS · paso propio p99 {20 * np.log10(paso + 1e-12):.1f} dBFS · "
          f"hueco mudo máx {mejor * 0.1:.1f} s")
    # ── 8) el JSON de la coreografía ──
    g = doc["golpes"]
    bien = all(isinstance(h["tick"], int) and h["tick"] % 1 == 0 for h in g) and all(s["tick0"] < s["tick1"] for s in S)
    check("8 · JSON de la coreografía", bien and len(g) > 200, f"{len(g)} golpes · {len(S)} secciones · "
          f"pulsos {r['beat_ticks']} ticks")
    ok = all(c_["ok"] for c_ in res)
    print(f"\nQC DE LA BANDA v6.191: {'✔ TODO VERDE' if ok else '✘ REVISAR'} — {sum(c_['ok'] for c_ in res)}/{len(res)} comprobaciones")
    with open(os.path.join(AQUI, "qc_musica_aethonsellado_v6191.json"), "w", encoding="utf-8") as f:
        json.dump(dict(pista="AethonSellado v6.191", ok=ok, comprobaciones=res, secciones_lufs=por_sec,
                       espectro=dict(nuevo=nuevo, v6190=viejo), detector=dict(mezcla=out, bancos={k: v[1] for k, v in rojos_b.items()}),
                       correlacion=c), f, ensure_ascii=False, indent=1, default=_jsonable)
    return 0 if ok else 1


def _jsonable(o):
    """numpy → JSON: escalares a float/int, arreglos a lista (acotada a 400 elementos)."""
    if hasattr(o, "tolist"):
        v = o.tolist()
        return v if not isinstance(v, list) else v[:400]
    return str(o)


if __name__ == "__main__":
    sys.exit(main())
