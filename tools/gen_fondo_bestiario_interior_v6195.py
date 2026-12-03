#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
gen_fondo_bestiario_interior_v6195.py — EL FONDO DEL MUNDO INTERIOR, SIN LA
PÁGINA (v6.195 · T7).

La letra: «del fondo del bestiario quita la página; que solo quede el paisaje
del mundo interior».

El fondo de la v6.193 (gen_fondo_bestiario_interior_v6193.py) era la cueva de
tinta del submundo del grimorio CON una página clavada en el suelo (la firma
«el mundo ES un libro»). La página muere: queda SOLO EL PAISAJE —
  · el DEGRADADO violeta profundo (la luz del mundo interior);
  · el HALO central (la luz del sello, detrás del monstruo);
  · las DOS MONTAÑAS DE TINTA en silueta (la cueva que respira);
  · las ESTRELLITAS de 4 puntas de la casa (el cielo del interior);
  · el tinte celeste-violeta claro para que CUALQUIER monstruo se lea
    encima (los monstruos del mod son oscuros: el fondo debe ser MEDIO,
    no negro).

Misma semilla y misma aritmética que la v6.193: el paisaje es EL MISMO, sólo
desaparece la página (verificación: ningún pálido de papel queda en el suelo).
"""
from PIL import Image, ImageDraw, ImageFilter
import math, random

W, H = 172, 118
DST = 'AethonMod/Content/UI/FondoBestiarioInterior.png'

rng = random.Random(6193)

# la paleta del mundo interior (la del SubmundoGrimorio)
VIOLETA_FONDO = (56, 36, 94)
VIOLETA_MEDIA = (86, 56, 138)
VIOLETA_LUZ = (124, 86, 186)
TINTA = (34, 20, 58)
ESTRELLA = (216, 190, 255)

img = Image.new('RGBA', (W, H), (0, 0, 0, 0))
P = img.load()

# ── EL DEGRADADO (la luz del interior: arriba más claro, abajo tinta) ──
for y in range(H):
    f = y / (H - 1)
    r = int(VIOLETA_FONDO[0] + (VIOLETA_MEDIA[0] - VIOLETA_FONDO[0]) * (1 - f))
    g = int(VIOLETA_FONDO[1] + (VIOLETA_MEDIA[1] - VIOLETA_FONDO[1]) * (1 - f))
    b = int(VIOLETA_FONDO[2] + (VIOLETA_MEDIA[2] - VIOLETA_FONDO[2]) * (1 - f))
    for x in range(W):
        P[x, y] = (r, g, b, 255)

# ── EL HALO CENTRAL (detrás del monstruo: la luz del sello, suave) ──
halo = Image.new('RGBA', (W, H), (0, 0, 0, 0))
hd = ImageDraw.Draw(halo)
hd.ellipse([W/2 - 58, H/2 - 48, W/2 + 58, H/2 + 48], fill=(*VIOLETA_LUZ, 150))
halo = halo.filter(ImageFilter.GaussianBlur(22))
img = Image.alpha_composite(img, halo)
P = img.load()

# ── LAS DOS MONTAÑAS DE TINTA (siluetas: la cueva que respira) ──
d = ImageDraw.Draw(img)
# la lejana (más clara, ondulada)
pts_lejana = [(0, H)]
for x in range(0, W + 8, 8):
    y = H * 0.62 + math.sin(x * 0.045 + 1.2) * 9 + math.sin(x * 0.11) * 4
    pts_lejana.append((x, y))
pts_lejana.append((W, H))
d.polygon(pts_lejana, fill=(*TINTA, 235))
# la cercana (oscura, con picos de roca de tinta)
pts_cerca = [(0, H)]
for x in range(0, W + 6, 6):
    base = H * 0.78 + math.sin(x * 0.06 + 3.1) * 7
    pico = 5 + 7 * ((math.sin(x * 0.23) + 1) / 2)   # los picos: la cresta rasgada de la roca
    pts_cerca.append((x, base - (pico if (x // 6) % 3 == 0 else 0)))
pts_cerca.append((W, H))
d.polygon(pts_cerca, fill=(*TINTA, 255))

# ── LAS ESTRELLITAS DE 4 PUNTAS (el cielo del interior — la firma) ──
def estrella4(cx, cy, largo, c, alfa=255):
    for i in range(-largo, largo + 1):
        a = int(alfa * (1 - abs(i) / (largo + 1)) ** 1.5)
        if 0 <= cx + i < W: P[cx + i, cy] = (*c, a)
        if 0 <= cy + i < H: P[cx, cy + i] = (*c, a)
    P[cx, cy] = (*c, alfa)

for _ in range(9):
    ex = rng.randint(8, W - 9)
    ey = rng.randint(6, int(H * 0.5))
    estrella4(ex, ey, rng.randint(2, 4), ESTRELLA, rng.randint(120, 210))

# (v6.195 — LA PÁGINA CLAVADA MURIÓ: sólo el paisaje)

img.save(DST)
print(f"fondo del bestiario: {W}×{H} → {DST}")

# ── LA VERIFICACIÓN ──
im = Image.open(DST).convert('RGBA')
px = im.load()
opacos = [(x, y) for y in range(H) for x in range(W) if px[x, y][3] > 200]
assert len(opacos) > W * H * 0.9, "el fondo debe ser CASI TODO opaco (es un fondo)"
# el brillo medio: NI negro NI blanco (el monstruo oscuro tiene que leerse)
lum = sum(0.299 * px[x, y][0] + 0.587 * px[x, y][1] + 0.114 * px[x, y][2] for x, y in opacos) / len(opacos)
print(f"luminancia media: {lum:.0f}/255 (objetivo 45-110: para que el monstruo oscuro se lea)")
assert 45 <= lum <= 110, "la luminancia del fondo se sale del rango legible"
# la esquina y el centro: no planas del todo (la escena tiene contenido)
esq = px[3, 3]; cen = px[W // 2, H // 2]
assert esq[3] == 255 and cen[3] == 255, "el fondo debe cubrir TODO el lienzo"
# T7: NINGÚN píxel de papel pálido en el suelo (la página murió): en el tercio
# inferior no hay ningún píxel claro (luminancia > 150) fuera de las estrellas
# (que viven en la mitad superior)
claros_suelo = [(x, y) for y in range(int(H * 0.62), H) for x in range(W)
                if (0.299 * px[x, y][0] + 0.587 * px[x, y][1] + 0.114 * px[x, y][2]) > 150]
assert not claros_suelo, f"quedan {len(claros_suelo)} píxeles claros en el suelo (¿la página?)"
print("FONDO DEL BESTIARIO v6.195 ✔ (opaco · luminancia legible · paisaje del interior · SIN página)")
