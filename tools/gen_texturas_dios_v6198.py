#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""gen_texturas_dios_v6198.py — LAS TEXTURAS PROPIAS DE LOS PROYECTILES
DEL DIOS (la carta: «Texturas propias para los proyectiles del jefe (hoy
usan el glow procedural; pediste sprites regenerados por código)»).

El estilo de la casa (gen_textura_estrella7): texturas BLANCAS con alfa
(el juego las tiñe), supersample 16×, borde antialias, cero halo plano.
Cuatro sprites para las familias visuales del Arsenal Divino:
  · NucleoDivino.png — el núcleo de las esferas: corazón brillante con
                       corona de agujas cortas (la firma del dios)
  · PuntaDivina.png  — la punta de la lanza: rombo afilado con filo
  · OjoDivino.png    — el ojo: almendra con iris y pupila vertical
  · AnilloDivino.png — el anillo rúnico de la marca: aro con muescas
"""
import math
import os

import numpy as np
from PIL import Image

RUTA = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                    "..", "AethonMod", "Content", "Effects", "Procedural")
SS = 16  # supersample


def guardar(nombre, lado, pinta):
    """pinta(x, y) → alfa 0..1 en coordenadas [0,1] — blanco con alfa."""
    n = lado * SS
    a = np.zeros((n, n), dtype=np.float64)
    for j in range(n):
        for i in range(n):
            a[j, i] = pinta(i / (n - 1), j / (n - 1))
    a = a.reshape(lado, SS, lado, SS).mean(axis=(1, 3))
    rgb = np.full((lado, lado, 3), 255, dtype=np.uint8)
    alfa = (np.clip(a, 0, 1) * 255).astype(np.uint8)
    img = Image.fromarray(np.dstack([rgb, alfa]))
    salida = os.path.join(RUTA, nombre)
    img.save(salida)
    print(f"[textura] {nombre} · {lado}×{lado} · alfa máx {alfa.max()}")


# ── 1. EL NÚCLEO: corazón brillante + corona de agujas cortas ──────────
def nucleo(x, y):
    dx, dy = x - 0.5, y - 0.5
    r = math.hypot(dx, dy)
    ang = math.atan2(dy, dx)
    nucleo_ = math.exp(-(r / 0.16) ** 2)
    aguja = 0.0
    for k in range(8):
        a0 = k * math.pi / 4
        d = abs(((ang - a0 + math.pi) % (2 * math.pi)) - math.pi)
        if d < 0.28 and 0.30 < r < 0.46:
            aguja = max(aguja, (1 - d / 0.28) ** 1.5 * (1 - (r - 0.30) / 0.16))
    return min(1.0, nucleo_ + aguja * 0.9)


# ── 2. LA PUNTA: rombo afilado con filo lateral ─────────────────────────
def punta(x, y):
    dx, dy = x - 0.5, y - 0.5
    rombo = 1 - (abs(dx) / 0.5 + abs(dy) / 0.14)
    if rombo <= 0:
        return 0.0
    return min(1.0, rombo ** 0.6)


# ── 3. EL OJO: almendra con iris y pupila vertical ─────────────────────
def ojo(x, y):
    dx, dy = x - 0.5, y - 0.5
    ancho = 0.30 * math.sqrt(max(0.0, 1 - (dx / 0.46) ** 2))
    if ancho <= 1e-9:
        return 0.0
    almendra = 1 - abs(dy) / ancho
    if almendra <= 0:
        return 0.0
    r = math.hypot(dx, dy)
    iris = math.exp(-((r - 0.13) / 0.05) ** 2)
    pupila = math.exp(-(dx / 0.025) ** 2) * (1 if r < 0.16 else 0)
    return min(1.0, almendra ** 0.5 * 0.45 + iris * 0.8 + pupila)


# ── 4. EL ANILLO: aro con muescas (la marca rúnica) ─────────────────────
def anillo(x, y):
    dx, dy = x - 0.5, y - 0.5
    r = math.hypot(dx, dy)
    ang = math.atan2(dy, dx)
    aro = math.exp(-((r - 0.40) / 0.045) ** 2)
    muesca = 0.55 + 0.45 * math.sin(ang * 12)
    return min(1.0, aro * muesca)


if __name__ == "__main__":
    guardar("NucleoDivino.png", 64, nucleo)
    guardar("PuntaDivina.png", 64, punta)
    guardar("OjoDivino.png", 48, ojo)
    guardar("AnilloDivino.png", 64, anillo)
    print("[listo] las cuatro texturas propias del Arsenal Divino")
