#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
=============================================================================
 control_positivo_v6190_v6191.py — LA PRUEBA POSITIVA DEL DETECTOR SOBRE LA
 BANDA SONORA REAL DE LA v6.190 (bancos e instrumentos)
=============================================================================
 LA LETRA (v6.191, N4): «lo que la hace chillona es eso que tiene a medias un
 acordeón u órgano muy molesto».

 El detector mide instrumentos y bancos, no desmezcla: en la mezcla completa de
 la v6.190 el ostinato de cuerdas (0,1 s por nota, a la misma altura que el
 tema) se sienta encima de los armónicos del órgano y nada sale «quieto». Lo
 que sí se puede medir — y es lo que el dueño oyó — es la partitura de la
 v6.190 desglosada: se importa musica_aethonsellado_v6190, se tocan sus seis
 secciones y, mientras suenan, se graba aparte lo que aporta CADA instrumento
 al banco «meta» (los metales-cuadrada por un lado, EL ÓRGANO DEL SELLO por
 otro, con sus notas y su ritmo de verdad).

 LA PRUEBA ES POSITIVA (✔) SI EL ÓRGANO REAL DE LA v6.190, CON SU PARTITURA
 DE VERDAD, SALE ROJO. Los bancos se miden y se informan tal cual salgan.

 Salida: la tabla por banco e instrumento y «PRUEBA POSITIVA v6.190: ✔/✘».
 El informe va a tools/detector_lengua_v6191_buses_v6190.json.
=============================================================================
"""
import os, sys, json, time
import numpy as np

AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQUI)
import detector_lengua_v6191 as D

BUSES = ["meta", "coro", "cuer", "bajo", "bat", "fx"]
SECCIONES_FN = (("intro", "intro"), ("sujeto épico", "sujeto_epico"), ("desarrollo", "desarrollo_oscuro"),
                ("clímax", "climax_epico"), ("final", "final_vacio"), ("lechos", "lechos"))


def grabar_instrumentos(M):
    """Envuelve metal()/organo() y P.poner para copiar, aparte, lo que cada uno
    aporta al banco «meta». La etiqueta la pone el instrumento que acaba de
    sonar; P.poner la lee, la graba y la apaga."""
    from forja_sonido_v6189 import SR, panoramica
    rec = {k: np.zeros_like(M.P.b["meta"]) for k in ("metal", "órgano")}
    tag = {"actual": None}

    def envolver(nombre, fn):
        def w(*a, **k):
            tag["actual"] = nombre
            return fn(*a, **k)
        return w
    M.metal = envolver("metal", M.metal)
    M.organo = envolver("órgano", M.organo)
    poner = M.P.poner

    def poner_grabando(bus, x, t0, pan=0.0, gan=1.0, envio=None):
        poner(bus, x, t0, pan, gan, envio)
        nombre = tag["actual"]
        tag["actual"] = None
        if bus != "meta" or nombre is None:
            return
        x64 = np.asarray(x, dtype=np.float64)
        if x64.ndim == 1:
            x64 = panoramica(x64, pan)
        i0 = int(round(t0 * SR))
        if 0 <= i0 < len(rec[nombre]):
            n = min(len(x64), len(rec[nombre]) - i0)
            rec[nombre][i0:i0 + n] += (x64[:n] * gan).astype(np.float32)
    M.P.poner = poner_grabando
    return rec


def medir(informe, rojos, clave, titulo, x, secciones):
    """Mide un banco o instrumento; guarda el veredicto bajo `clave` (el que lee el resumen)."""
    if np.abs(x).max() < 1e-6:
        print(f"\n■ {titulo}: vacío")
        rojos[clave] = None
        return None
    rojo, out = D.analizar(x.astype(np.float64), secciones)
    D.imprimir(titulo, rojo, out)
    rojos[clave] = bool(rojo)
    informe[clave] = dict(titulo=titulo, rojo=bool(rojo), medidas=out)
    return rojo


def main():
    import musica_aethonsellado_v6190 as M
    rec = grabar_instrumentos(M)
    print(f"Render de la v6.190 ({M.BPM} BPM · {M.N_BARS} compases · {M.DUR:.1f} s)…", flush=True)
    for nombre, fn in SECCIONES_FN:
        t0 = time.time()
        getattr(M, fn)()
        print(f"  {nombre:12s} {time.time() - t0:6.1f} s", flush=True)
    secciones = [(s.nombre, s.t_inicio, s.fin_o(M.DUR, None)) for s in M.SECCIONES]
    informe, rojos = {}, {}
    # 1) los instrumentos del banco «meta», con su partitura de verdad
    organo = medir(informe, rojos, "órgano", "INSTRUMENTO v6.190 «órgano del sello» solo, con su partitura (90.0 s)",
                   rec["órgano"], secciones)
    medir(informe, rojos, "metal", "INSTRUMENTO v6.190 «metales-cuadrada» solos, con su partitura (90.0 s)",
          rec["metal"], secciones)
    # 2) los bancos
    for bus in BUSES:
        medir(informe, rojos, bus, f"BANCO v6.190 «{bus}» aislado ({M.DUR:.1f} s)", M.P.b[bus], secciones)
    ok = bool(organo)
    print(f"\nPRUEBA POSITIVA v6.190: {'✔' if ok else '✘'} — el órgano real de la v6.190 con su partitura "
          f"{'es ROJO' if ok else 'NO es ROJO'} · metales-cuadrada "
          f"{'ROJO' if rojos.get('metal') else 'VERDE'} · banco meta {'ROJO' if rojos.get('meta') else 'VERDE'} · "
          f"coro {'ROJO' if rojos.get('coro') else 'VERDE'} · cuerdas {'ROJO' if rojos.get('cuer') else 'VERDE'} · "
          f"bajo {'ROJO' if rojos.get('bajo') else 'VERDE'} · batería {'ROJO' if rojos.get('bat') else 'VERDE'} · "
          f"fx {'ROJO' if rojos.get('fx') else 'VERDE'}")
    with open(os.path.join(AQUI, "detector_lengua_v6191_buses_v6190.json"), "w", encoding="utf-8") as f:
        json.dump({"pista": "AethonSellado v6.190 por bancos e instrumentos", "positiva_organo": ok, "rojo": rojos,
                   "bancos": informe}, f, ensure_ascii=False, indent=1)
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
