#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
gen_textura_tirapagina_v6192.py — LA TIRA DE PÁGINA RASGADA (v6.192 · T1).

La letra: «esas Sombras 119/120, deben ser sombras de la pagina» — los brazos
del despertar eran tinta genérica (cápsulas negras + filo violeta): podían ser
de cualquier arma. Ahora el brazo ES PÁGINA: una tira de papel pergamino con
el borde RASGADO (el desgarro de arrancarla del grimorio), LÍNEAS DE ESCRITURA
en tinta violeta (la letra del libro) y manchas de humedad.

256×64 RGBA · determinista (semilla fija — la casa no tira dados).
Bandas verticales de 32 px: el brazo muestrea UNA banda por segmento
(QuadSrc) — 8 tiras con su rasgado DISTINTO dentro de la misma textura.
"""
from PIL import Image, ImageDraw
import math

W, H = 256, 64
DST = 'AethonMod/Content/Effects/Procedural/TiraPagina.png'

# la paleta de la casa (gen_pagina_final_v65065)
PAPEL = (206, 199, 216)
PAPEL_SOMBRA = (156, 148, 172)
PAPEL_CLARO = (232, 228, 240)
TINTA = (44, 24, 64)
TINTA_VIOLETA = (108, 66, 178)
MANCHA = (172, 156, 140)

import random
rng = random.Random(6192)

img = Image.new('RGBA', (W, H), (0, 0, 0, 0))
P = img.load()
d = ImageDraw.Draw(img)


def ruido_borde(x, semilla):
    """El caminar del borde rasgado: 2-3 picos por banda de 32."""
    r = random.Random(semilla * 7919 + x)
    return 2.5 + r.random() * 5.5 + 2.0 * math.sin(x * 0.35 + semilla)


# ── LAS 8 BANDAS: cada una una tira con SU rasgado ──
for banda in range(8):
    x0, x1 = banda * 32, banda * 32 + 32
    alto_top = [ruido_borde(x, banda * 3 + 1) for x in range(x0, x1)]
    alto_bot = [ruido_borde(x, banda * 7 + 2) for x in range(x0, x1)]
    for x in range(x0, x1):
        yt = int(round(alto_top[x - x0]))
        yb = int(round(H - alto_bot[x - x0]))
        for y in range(max(0, yt), min(H, yb)):
            # el papel: veta vertical suave + oscurecido en el borde rasgado
            veta = 0.94 + 0.06 * math.sin((y * 0.22) + banda * 2.1)
            cerca_borde = min(y - yt, yb - 1 - y) / max(1.0, (yb - yt) / 2.0)
            c = tuple(int(c * veta) for c in PAPEL)
            if cerca_borde < 0.18:
                c = tuple(int(c * 0.82) for c in PAPEL_SOMBRA)
            P[x, y] = (c[0], c[1], c[2], 255)
    # UNA FIBRA clara por banda (el hilo del papel desgarrado)
    yf = 10 + banda * 6
    for x in range(x0 + 3, x1 - 3):
        if (x * 13 + banda * 29) % 5 < 2:
            P[x, yf] = (*PAPEL_CLARO, 235)

# ── LA ESCRITURA: 4 renglones de tinta violeta (la letra del libro) ──
renglones = [14, 26, 38, 50]
for i, ry in enumerate(renglones):
    r = random.Random(1000 + i)
    x = r.randint(6, 16)
    while x < W - 10:
        # cada «palabra»: 3-7 trazos cortos con variación de altura
        largo = r.randint(3, 7)
        for k in range(largo):
            xx = x + k * 3
            if xx >= W - 6:
                break
            h = r.randint(2, 5)
            for y in range(ry - h // 2, ry + h // 2 + 1):
                if P[xx, y][3] > 0:
                    P[xx, y] = (*TINTA, 235) if r.random() < 0.8 else (*TINTA_VIOLETA, 235)
        x += largo * 3 + r.randint(4, 9)   # el espacio entre palabras
    # UNA RUNA por renglón (el sello del grimorio): un circulito con punto
    xr = r.randint(20, W - 20)
    d.ellipse([xr - 2, ry - 3, xr + 2, ry + 3], fill=(*TINTA_VIOLETA, 255))
    P[xr, ry] = (*PAPEL_CLARO, 255)

# ── LAS MANCHAS (2-3 por la tira: la página vivió cosas) ──
for i in range(6):
    r = random.Random(500 + i)
    cx, cy, rad = r.randint(10, W - 10), r.randint(8, H - 8), r.randint(4, 9)
    for x in range(cx - rad, cx + rad):
        for y in range(cy - rad, cy + rad):
            dd = math.hypot(x - cx, y - cy)
            if dd < rad and P[x, y][3] > 0 and r.random() < 0.5:
                a = P[x, y]
                P[x, y] = (*MANCHA, a[3]) if dd < rad * 0.6 else a

img.save(DST)
print(f"TiraPagina.png {W}x{H} → {DST}")
# verificación: no en blanco, borde rasgado real
al = [P[x, y][3] for x in range(W) for y in (0, 1, H - 1, H - 2)]
print("alfa del borde (0 = rasgado):", sum(al) / len(al))
interior = [P[x, 32][3] for x in range(W)]
print("alfa del centro:", sum(interior) / len(interior))
