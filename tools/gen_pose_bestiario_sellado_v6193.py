#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
gen_pose_bestiario_sellado_v6193.py — LA POSE DEL BESTIARIO (v6.193 · T8).

La letra: «en el bestiario Aethon Sellado esta descentrado tanto en su
casilla como en el panel de informacion del bestiario».

LA CAUSA: el Sellado NO tenía pose de bestiario — los demás jefes del mod
usan su <Nombre>_PoseBestiario.png de 112×112 con NPCBestiaryDrawOffset
(CustomTexturePath + Scale + PortraitScale); el Sellado caía al retrato
por defecto de vanilla, que escala su sprite (50×66) con offsets propios
y lo deja descentrado en la casilla Y en el panel.

LA POSE (píxel art de la casa, 112×112, CENTRADA por construcción):
  · EL NÚCLEO del dios: la almendra oscura del sello (el cuerpo 50×66
    re-escalado y centrado a mano en el lienzo — con su borde violeta).
  · LA CORONA DE LOS ONCE OJOS: 11 ojos alrededor (la firma del jefe:
    «los once ojos»), cada uno con su almendra clara y su iris PUNTO
    violeta (la letra: «el iris es importante que lo pongas»).
  · EL FONDO: transparente (el fondo del panel lo pone el juego).
"""
from PIL import Image, ImageDraw
import math

W = H = 112
DST = 'AethonMod/Content/NPCs/AethonSellado_PoseBestiario.png'

NEGRO = (14, 8, 24)
NEGRO_MED = (26, 16, 44)
VIOLETA = (108, 66, 178)
VIOLETA_BORDE = (150, 108, 216)
ALMENDRA = (216, 205, 238)
IRIS = (96, 200, 216)     # el iris CELESTE del sello (vivo sobre la esclerótica)
BLANCO = (248, 246, 252)
ORO = (226, 178, 92)

img = Image.new('RGBA', (W, H), (0, 0, 0, 0))
P = img.load()
d = ImageDraw.Draw(img)

cx, cy = W / 2, H / 2


def px(x, y, c, a=255):
    if 0 <= x < W and 0 <= y < H:
        P[x, y] = (c[0], c[1], c[2], a)


# ── EL NÚCLEO: el cuerpo del dios (la silueta del sprite real, simplificada
#    en una almendra vertical oscura con su borde violeta — la lectura del
#    jefe en 112 px) ──
rx, ry = 17, 30   # el semieje de la almendra
for y in range(H):
    for x in range(W):
        dx, dy = (x - cx) / rx, (y - cy) / ry
        r = dx * dx + dy * dy
        if r < 1.0:
            c = NEGRO if r < 0.78 else NEGRO_MED
            if 0.86 <= r < 1.0:
                c = VIOLETA
            if 0.78 <= r < 0.86:
                c = VIOLETA_BORDE
            px(x, y, c)

# ── EL OJO MAYOR DEL DIOS (el que la corona le robó): una almendra clara
#    con SU iris mirando al frente, en el corazón del cuerpo ──
for y in range(int(cy) - 8, int(cy) + 9):
    for x in range(int(cx) - 13, int(cx) + 14):
        dx, dy = (x - cx) / 13, (y - cy) / 8
        if dx * dx + dy * dy <= 1.0:
            px(x, y, ALMENDRA)
# el iris: el disco celeste con su pupila oscura
for y in range(int(cy) - 5, int(cy) + 6):
    for x in range(int(cx) - 5, int(cx) + 6):
        if math.hypot(x - cx, y - cy) < 5.2:
            px(x, y, IRIS)
for y in range(int(cy) - 2, int(cy) + 3):
    for x in range(int(cx) - 2, int(cx) + 3):
        if math.hypot(x - cx, y - cy) < 2.2:
            px(x, y, NEGRO)
px(int(cx), int(cy) - 2, BLANCO, 235)   # el brillo del iris

# ── LA CORONA DE LOS ONCE OJOS: 11 ojos en órbita (la firma del jefe),
#    cada uno almendra clara + iris PUNTO ──
for i in range(11):
    ang = -math.pi / 2 + i * (2 * math.pi / 11)
    ox = cx + math.cos(ang) * 44
    oy = cy + math.sin(ang) * 44
    # el tallito que une el ojo con el cuerpo (el hilo del sello)
    for s in range(30, 44, 2):
        hx = cx + math.cos(ang) * s
        hy = cy + math.sin(ang) * s
        px(int(hx), int(hy), VIOLETA, 200)
    # la almendra del ojo (5×3), apuntando al centro
    for dy in (-2, -1, 0, 1, 2):
        for dx in (-3, -2, -1, 0, 1, 2, 3):
            if (dx / 3.2) ** 2 + (dy / 2.4) ** 2 <= 1.0:
                px(int(ox) + dx, int(oy) + dy, ALMENDRA)
    # EL IRIS: el punto celeste (la letra: el iris SIEMPRE)
    px(int(ox), int(oy), IRIS)
    px(int(ox) + 1, int(oy), IRIS)

# ── LAS RUNAS DEL BORDE (4 destellos dorados en las diagonales: el marco
#    del sello) ──
for k in range(4):
    ang = math.pi / 4 + k * math.pi / 2
    rx_, ry_ = cx + math.cos(ang) * 36, cy + math.sin(ang) * 36
    px(int(rx_), int(ry_), ORO)
    px(int(rx_) + 1, int(ry_), ORO)
    px(int(rx_), int(ry_) + 1, ORO)

img.save(DST)
print(f"pose del bestiario: {W}×{H} → {DST}")

# ── LA VERIFICACIÓN: centrada de verdad ──
im = Image.open(DST).convert('RGBA')
px2 = im.load()
sx = sy = n = 0
xs, ys = [], []
for y in range(H):
    for x in range(W):
        if px2[x, y][3] > 40:
            sx += x; sy += y; n += 1
            xs.append(x); ys.append(y)
mcx, mcy = sx / n, sy / n
print(f"centro de masa ({mcx:.1f}, {mcy:.1f}) vs centro del lienzo ({W/2}, {H/2}) "
      f"· desviación ({mcx - W/2:+.1f}, {mcy - H/2:+.1f}) px")
print(f"caja: x {min(xs)}-{max(xs)} · y {min(ys)}-{max(ys)} "
      f"(holgura izq {min(xs)} der {W-1-max(xs)} arriba {min(ys)} abajo {H-1-max(ys)})")
assert abs(mcx - W / 2) <= 2.0 and abs(mcy - H / 2) <= 2.0, "la pose NO está centrada"
assert min(xs) >= 1 and max(xs) <= W - 2 and min(ys) >= 1 and max(ys) <= H - 2, "se sale del lienzo"
iris_n = sum(1 for y in range(H) for x in range(W)
             if px2[x, y][3] > 40 and px2[x, y][:3] == IRIS)
print(f"puntos de iris celestes: {iris_n} (el mayor + los 11 de la corona)")
assert iris_n >= 20, "faltan iris en la corona"
print("POSE DEL BESTIARIO ✔ CENTRADA Y CON IRIS")
