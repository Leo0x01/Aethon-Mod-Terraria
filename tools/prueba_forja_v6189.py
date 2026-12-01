#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# prueba_forja_v6189.py — la prueba de la Forja: ejercita el motor completo y demuestra
# que el QC aprueba lo bueno y RECHAZA lo malo (pitido puro, clic de arranque, hueco, agudos).
#   python3 tools/prueba_forja_v6189.py
import os, sys, json
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from forja_sonido_v6189 import (Forja, qc_sonido, hoja_espectrogramas, seno, sierra, campana, ruido_rosa,
                                ruido_blanco, filtro_variable, banco_bandas, golpe, adsr, globo, ventana, ticks)

SAL = "/tmp/forja_prueba"
os.makedirs(SAL, exist_ok=True)
SR = 44100

# 1) barrido de ruido (inhala: banda 300→3000 Hz) — el filtro variable sin costuras
f = Forja(1.3, semilla=1)
n = f.n
centro = np.geomspace(300.0, 3000.0, n)
barrido = filtro_variable(ruido_blanco(n, f.rng), "band", centro, orden=2, octavas=1.2)
barrido *= adsr(n, 0.9, 0.02, 1.0, 0.3, curva=1.4)
f.mezclar(barrido * 0.6, 0.0, etiqueta="inhala")
# chasquido al final (la estrella queda pequeña y blanca)
chasq = seno(1800.0, f.t) * golpe(n, 0.03, 0.001)
f.mezclar(chasq * 0.5, 1.0, etiqueta="chasquido")
r1 = f.exportar(os.path.join(SAL, "prueba_barrido.wav"), sala_mezcla=0.18, sala_cola=0.5, fundido_out=0.02)

# 2) campana con sala + eco (dos actos)
f = Forja(2.5, semilla=2)
n = f.n
c1 = campana(220.0, f.t) * 0.5
f.mezclar(c1, 0.0, etiqueta="campana")
c2 = campana(330.0, f.t) * 0.4
f.mezclar(c2, 0.5, etiqueta="campana2")
r2 = f.exportar(os.path.join(SAL, "prueba_campana.ogg"), sala_mezcla=0.35, sala_cola=1.2, t60=1.6, fundido_out=0.05)

# 3) deliberately MALO: pitido puro + clic de arranque + hueco + agudos
f = Forja(2.0, semilla=3)
n = f.n
malo = seno(3200.0, f.t) * 0.9
malo[:200] = 0.95                      # clic de arranque
malo[int(0.8 * SR):int(1.3 * SR)] = 0.0  # hueco interior
malo += ruido_blanco(n, f.rng) * 0.3 * 0.0
malo[int(1.3 * SR):] += ruido_blanco(n - int(1.3 * SR), f.rng) * 0.6  # siseo final
import forja_sonido_v6189 as F
F.exportar(malo, os.path.join(SAL, "prueba_malo.wav"), techo_db=-1.0, fundido_in=0.0, fundido_out=0.0)

# QC
esp = {
    "prueba_barrido.wav": {"duracion": 1.3 + 0.5, "actos": [(0.0, "inhala", "hinchazon"), (1.0, "chasquido")], "tol_actos": 0.05, "max_agudos": 0.3},
    "prueba_campana.ogg": {"duracion": 2.5 + 1.2, "actos": r2["marcas"], "tol_actos": 0.05},
    "prueba_malo.wav": {"duracion": 2.0},
}
rutas = [os.path.join(SAL, k) for k in esp]
todo_ok = True
for ruta in rutas:
    r = qc_sonido(ruta, esp[os.path.basename(ruta)])
    print(("✔" if r["ok"] else "✘"), os.path.basename(ruta), json.dumps(r["medidas"], ensure_ascii=False))
    for x in r["fallos"]: print("    ✘", x)
    for a in r["actos"]: print("    acto", a)
    todo_ok = todo_ok and r["ok"]
# la prueba pasa si lo bueno está verde y lo malo está rojo
rb = qc_sonido(rutas[0], esp["prueba_barrido.wav"]); rc = qc_sonido(rutas[1], esp["prueba_campana.ogg"]); rm = qc_sonido(rutas[2], esp["prueba_malo.wav"])
veredicto = rb["ok"] and rc["ok"] and (not rm["ok"])
print("VEREDICTO FORJA:", "✔ bueno verde / malo rojo" if veredicto else "✘ REVISAR", "· fallos del malo:", rm["fallos"])
print(hoja_espectrogramas(rutas, os.path.join(SAL, "hoja.png"), titulo="Prueba de la Forja v6.189"))
sys.exit(0 if veredicto else 1)
