#!/usr/bin/env python3
"""inspecciona_iconos_v6217.py — mira (sin editar) los 3 iconos de buff fuera
del estándar 32x32 antes de corregirlos (v6.217). Uso: python3 -I scripts/inspecciona_iconos_v6217.py"""
import sys
from PIL import Image

RAIZ = "/home/z/my-project/mod/Aethon-Mod-Terraria/AethonMod/Content/"
RUTAS = ["Buffs/JuicioDelAlba.png", "Buffs/VastagoDelEternoBuff.png", "Mounts/AndarEstelarBuff.png",
         "Buffs/OjoEternoBuff.png", "Buffs/AuraVacioBuff.png"]


def stats(ruta):
    im = Image.open(RAIZ + ruta).convert("RGBA")
    w, h = im.size
    a = im.getchannel("A")
    bbox = a.getbbox()
    px = im.load()
    vis = sum(1 for y in range(h) for x in range(w) if px[x, y][3] > 0)
    opaco = sum(1 for y in range(h) for x in range(w) if px[x, y][3] >= 250)
    # alfa media de cada borde
    bordes = {
        "arriba": sum(px[x, 0][3] for x in range(w)) / w,
        "abajo": sum(px[x, h - 1][3] for x in range(w)) / w,
        "izq": sum(px[0, y][3] for y in range(h)) / h,
        "der": sum(px[w - 1, y][3] for y in range(h)) / h,
    }
    # color medio de los píxeles opacos
    r = g = b = 0
    for y in range(h):
        for x in range(w):
            p = px[x, y]
            if p[3] >= 250:
                r += p[0]; g += p[1]; b += p[2]
    n = max(1, opaco)
    print("%-34s %dx%d  visible %d (%.0f%%)  opaco %d (%.0f%%)  bbox %s" % (ruta, w, h, vis, 100 * vis / (w * h), opaco, 100 * opaco / (w * h), bbox))
    print("   alfa de borde: " + " · ".join("%s %.0f" % (k, v) for k, v in bordes.items()))
    print("   color medio opaco: (%d, %d, %d)" % (r / n, g / n, b / n))
    print("   esquinas RGBA:", px[0, 0], px[w - 1, 0], px[0, h - 1], px[w - 1, h - 1])


for r in RUTAS:
    stats(r)
