#!/usr/bin/env python3
"""compara_reescalado_v6217.py — mide qué reescalado 32x32 respeta mejor los
dos sprites de buff sin generador (JuicioDelAlba 24x24 · VastagoDelEternoBuff
30x30). Lee los originales de git HEAD y escribe candidatos a /tmp/render/escala/.
Métricas (todo en espacio premultiplicado, lo que se ve):
  · colores: cuántos colores distintos tiene el resultado (el original es
    pixel art nítido; un reescalado que inventa miles de colores borra)
  · niebla: píxeles con alfa 1..24 cuyo entorno NO toca la silueta del
    original (halos de "ringing": velos y motas fuera de la figura)
  · vuelta: el candidato devuelto al tamaño original (filtro BOX = el
    promedio de área, el ojo a esa escala) contra el original, error medio
"""
import io
import pathlib
import subprocess

from PIL import Image, ImageFilter

REPO = pathlib.Path("/home/z/my-project/mod/Aethon-Mod-Terraria")
SAL = pathlib.Path("/tmp/render/escala")
SAL.mkdir(parents=True, exist_ok=True)
RUTAS = ["AethonMod/Content/Buffs/JuicioDelAlba.png", "AethonMod/Content/Buffs/VastagoDelEternoBuff.png"]
FILTROS = [("vecino", Image.NEAREST), ("bilineal", Image.BILINEAR), ("bicubico", Image.BICUBIC), ("lanczos", Image.LANCZOS)]


def original(r):
    b = subprocess.run(["git", "-C", str(REPO), "show", "HEAD:" + r], capture_output=True, check=True).stdout
    return Image.open(io.BytesIO(b)).convert("RGBA")


def niebla(cand, orig):
    """Alfa 1..24 lejos de la silueta: mapea cada píxel del candidato al
    original y mira si a ±1 del punto mapeado hay algo del original."""
    ow, oh = orig.size
    op = orig.getchannel("A").load()
    cp = cand.load()
    n = 0
    for y in range(32):
        for x in range(32):
            a = cp[x, y][3]
            if not 1 <= a <= 24:
                continue
            sx, sy = (x + 0.5) * ow / 32.0 - 0.5, (y + 0.5) * oh / 32.0 - 0.5
            toca = False
            for dy in (-1, 0, 1, 2):
                for dx in (-1, 0, 1, 2):
                    ox, oy = int(sx + dx), int(sy + dy)
                    if 0 <= ox < ow and 0 <= oy < oh and op[ox, oy] > 0:
                        toca = True
            if not toca:
                n += 1
    return n


def vuelta(cand, orig):
    v = cand.convert("RGBa").resize(orig.size, Image.BOX)
    dif = [abs(a - b) for p, q in zip(orig.convert("RGBa").getdata(), v.getdata()) for a, b in zip(p, q)]
    return sum(dif) / len(dif), max(dif)


for r in RUTAS:
    orig = original(r)
    colores_orig = len(set(orig.getdata()))
    semi_orig = sum(1 for p in orig.getdata() if 0 < p[3] < 255)
    print("%s — original %dx%d · %d colores · %d semitransparentes" % (pathlib.Path(r).name, orig.width, orig.height, colores_orig, semi_orig))
    for nombre, f in FILTROS:
        cand = orig.convert("RGBa").resize((32, 32), f).convert("RGBA")
        cand.save(SAL / ("%s_%s.png" % (pathlib.Path(r).stem, nombre)))
        colores = len(set(cand.getdata()))
        semi = sum(1 for p in cand.getdata() if 0 < p[3] < 255)
        m, mx = vuelta(cand, orig)
        print("   %-9s colores %4d · semitransparentes %3d · niebla %3d · vuelta media %.2f máx %3d"
              % (nombre, colores, semi, niebla(cand, orig), m, mx))
