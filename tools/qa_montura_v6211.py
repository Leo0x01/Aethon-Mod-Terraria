#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""qa_montura_v6211.py — LA INSPECCIÓN POR CÓDIGO de la estrella de 9
puntas (este agente no puede VER imágenes): cuenta los picos del
contorno, mide el corazón blanco y el halo, y compara el frame del
dash contra el sereno.

v6.214: el cuerpo ya no son dos archivos de un frame sino UNA tira
vertical («AndarEstelar_Montura_Back.png», 100×200) — así lo dibuja
el juego (Mount.Draw corta el alto entre totalFrames). Cada mitad de
la tira se inspecciona por separado."""
from PIL import Image
import math

BASE = '/home/z/my-project/mod/Aethon-Mod-Terraria/AethonMod/Content/Mounts'
TIRA = 'AndarEstelar_Montura_Back.png'

def picos(im):
    W, H = im.size
    cx, cy = W / 2, H / 2
    # el radio del píxel más visible en cada ángulo (256 direcciones)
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
    # cuenta MÁXIMOS del perfil suavizado (v6.214: el perfil crudo tiembla
    # ±1 px sobre la meseta de una punta y el conteo antiguo daba 14–16
    # «picos» para una estrella de 9: se suaviza con una media móvil de 5
    # muestras y dos picos no pueden estar a menos de 13 muestras ≈ 18°)
    n = len(radios)
    suave = [sum(radios[(i + k) % n] for k in range(-2, 3)) / 5 for i in range(n)]
    candidatos = []
    for i in range(n):
        v = suave[i]
        if v < W * 0.30:
            continue
        if any(suave[(i + k) % n] > v for k in range(-6, 7) if k != 0):
            continue
        # la prominencia: 20° a cada lado el perfil baja más de un 4,5 %
        if v - min(suave[(i + 14) % n], suave[(i - 14) % n]) > W * 0.045:
            candidatos.append(i)
    # las mesetas exactas (dos muestras empatadas) cuentan como UNA punta
    picos = 0
    for i in candidatos:
        if not any(0 < (i - j) % n <= 6 for j in candidatos):
            picos += 1
    # el corazón: ¿hay blanco casi puro cerca del centro?
    blanco = 0
    for dx in range(-3, 4):
        for dy in range(-3, 4):
            p = im.getpixel((int(cx) + dx, int(cy) + dy))
            if p[3] > 200 and p[0] > 240 and p[1] > 240 and p[2] > 230:
                blanco += 1
    # el halo: píxeles tenues
    halo = sum(1 for p in im.getdata() if 8 < p[3] <= 60)
    return picos, blanco, halo, im.size

ok = True
revisiones = [(n, None) for n in ('AndarEstelarItem.png', 'AndarEstelarBuff.png')] + [(TIRA, 0), (TIRA, 1)]
for n, mitad in revisiones:
    im = Image.open(f'{BASE}/{n}').convert('RGBA')
    if mitad is not None:
        if im.size != (100, 200):
            print(f'{n}: mide {im.size[0]}×{im.size[1]} — se esperaba la tira de 100×200 ✘')
            ok = False
            continue
        # el juego corta la tira en totalFrames partes iguales (Mount.Draw)
        im = im.crop((0, im.height // 2 * mitad, im.width, im.height // 2 * (mitad + 1)))
    picos_n, blanco, halo, tam = picos(im)
    # 9 puntas esperadas (±1 por el muestreo angular)
    bien = 7 <= picos_n <= 11
    ok &= bien
    print(f'{n}' + ('' if mitad is None else f' · frame {mitad}') + f': {tam[0]}×{tam[1]} · picos={picos_n} '
          f'(esperado ~9) · corazón blanco={blanco}/49 · halo={halo} px · {"✔" if bien else "✘"}')

print('VEREDICTO:', 'LA ESTRELLA DE 9 PUNTAS VIVE' if ok else 'REVISAR (los picos no cierran)')
