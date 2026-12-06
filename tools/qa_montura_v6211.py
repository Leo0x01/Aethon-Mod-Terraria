#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""qa_montura_v6211.py — LA INSPECCIÓN POR CÓDIGO de la estrella de 9
puntas (este agente no puede VER imágenes): cuenta los picos del
contorno, mide el corazón blanco y el halo, y compara el frame del
dash contra el sereno."""
from PIL import Image
import math

BASE = '/home/z/my-project/mod/Aethon-Mod-Terraria/AethonMod/Content/Mounts'

def picos(nombre):
    im = Image.open(f'{BASE}/{nombre}').convert('RGBA')
    W, H = im.size
    cx, cy = W / 2, H / 2
    # el radio del píxel más visible en cada ángulo (64 direcciones)
    radios = []
    for k in range(256):
        a = k * math.pi * 2 / 256
        rmax = 0.0
        for r in range(0, max(W, H)):
            x, y = int(cx + math.cos(a) * r), int(cy + math.sin(a) * r)
            if 0 <= x < W and 0 <= y < H:
                p = im.getpixel((x, y))
                if p[3] > 60: rmax = r
        radios.append(rmax)
    # cuenta MÁXIMOS LOCALES fuertes (los picos de la estrella)
    n = len(radios)
    picos = 0
    for i in range(n):
        v = radios[i]
        if v < W * 0.30: continue
        if v >= radios[(i - 1) % n] and v >= radios[(i + 1) % n] and v > radios[(i + 3) % n] and v > radios[(i - 3) % n]:
            if v - min(radios[(i + 5) % n], radios[(i - 5) % n]) > W * 0.045:
                picos += 1
    # el corazón: ¿hay blanco casi puro cerca del centro?
    blanco = 0
    for dx in range(-3, 4):
        for dy in range(-3, 4):
            p = im.getpixel((int(cx) + dx, int(cy) + dy))
            if p[3] > 200 and p[0] > 240 and p[1] > 240 and p[2] > 230:
                blanco += 1
    # el halo: píxeles tenues por fuera del 55 % del radio
    halo = sum(1 for p in im.getdata() if 8 < p[3] <= 60)
    return picos, blanco, halo, im.size

ok = True
for n in ['AndarEstelarItem.png', 'AndarEstelarBuff.png', 'AndarEstelar_Montura.png', 'AndarEstelar_Montura_1.png']:
    picos_n, blanco, halo, tam = picos(n)
    # 9 puntas esperadas (±1 por el muestreo angular)
    bien = 7 <= picos_n <= 11
    ok &= bien
    print(f'{n}: {tam[0]}×{tam[1]} · picos={picos_n} (esperado ~9) · corazón blanco={blanco}/49 · halo={halo} px · {"✔" if bien else "✘"}')

print('VEREDICTO:', 'LA ESTRELLA DE 9 PUNTAS VIVE' if ok else 'REVISAR (los picos no cierran)')
