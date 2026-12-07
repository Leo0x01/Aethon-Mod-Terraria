#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
════════════════════════════════════════════════════════════════════
  gen_montura_andar_estelar_v6211.py — LA MONTURA «ANDAR ESTELAR»
════════════════════════════════════════════════════════════════════

LA CARTA: «crea una montura que tenga dash, esta montura sera una
estrellita cardinal de 9 puntas luminosa y brillante que dejara un
rastro de polvo brilloso que seran pequeñas estrellitas de 4 puntas»
+ «el sprite del item de la montura sera una estrellita cardinal de 9
puntas» + «el icono para el buff Presencia Estelar y Andar Estelar
debe ser el mismo» + «recuerda hacer el icono de buff con la Sforja y
el taller».

LA ESTRELLA CARDINAL DE 9 PUNTAS (la geometría):
  · NUEVE PUNTAS: la estrella {9/4} — de vértice en vértice se salta
    4 lugares: nueve puntas LARGAS y nueve vértices interiores. Es la
    estrella «cardinal» de la casa: una punta por cada dirección del
    mundo y una NOVENA que apunta ADENTRO (la que te mira).
  · EL CUERPO: el contorno cerrado de los 18 vértices (9 exteriores a
    radio R, 9 interiores a radio R·0,42), relleno de luz — el
    degradé radial del corazón blanco-oro al filo celeste.
  · EL FILO: contorno violeta-oro de la casa (2 px) — la estrella
    ARDE en el borde (la lección del sol de oscuridad).
  · EL GLYPO: en el corazón, un núcleo blanco de nieve con su propio
    mini-destello de 4 puntas (la firma de la casa).

SPRITES GENERADOS (todos con la SForja — hdcuadrado + _glow):
  · AndarEstelarItem.png        30×30   el ítem de la montura
  · AndarEstelarBuff.png        22×22   EL ICONO COMPARTIDO de los dos
                                       buffs (Andar Estelar y
                                       Presencia Estelar — la carta:
                                       el mismo)
  · AndarEstelar_Montura_Back.png  100×200  EL CUERPO: UNA tira
                                       vertical con los 2 frames — arriba
                                       el sereno (frame 0), abajo el del
                                       DASH (frame 1: la estrella rotada
                                       20°). tML dibuja el cuerpo con el
                                       archivo «{Textura}_Back» y corta
                                       cada frame dividiendo el alto por
                                       MountData.totalFrames.
"""
import sys, math
from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, '/home/z/my-project/mod/Aethon-Mod-Terraria/tools')
import sforja

DESTINO = '/home/z/my-project/mod/Aethon-Mod-Terraria/AethonMod/Content/Mounts'
import os
os.makedirs(DESTINO, exist_ok=True)

# LA PALETA DE LA ESTRELLA (la casa: blanco-oro con filo celeste-violeta)
ORO = (255, 228, 140)
ORO_HONDO = (255, 196, 84)
NIEVE = (255, 252, 244)
CELESTE = (150, 200, 255)
VIOLETA = (168, 110, 240)


def vertices_estrella(cx, cy, r_ext, r_int, rotacion=0.0):
    """LOS 18 VÉRTICES de la estrella {9/4}: exterior, interior,
    exterior… (el contorno CIERRA solo)."""
    pts = []
    for k in range(18):
        r = r_ext if k % 2 == 0 else r_int
        a = rotacion - math.pi / 2 + k * math.pi / 9
        pts.append((cx + math.cos(a) * r, cy + math.sin(a) * r))
    return pts


def pinta_estrella(d, W, H, tam, estirada=0.0, rotacion=0.0):
    """LA ESTRELLA CARDINAL: el cuerpo con degradé de luz + el filo
    ardiente + el corazón de nieve. `estirada` (0..1): el frame del
    dash — las puntas del EJE crecen, las laterales se afilan."""
    cx, cy = W / 2, H / 2
    r_ext = tam * 0.50
    r_int = r_ext * (0.40 - 0.06 * estirada)

    def radio(k, r):
        # EL ESTIRAMIENTO DEL DASH: la punta que apunta ARRIBA (k=0)
        # y la de abajo (k=9) crecen; las laterales encogen un poco
        if estirada <= 0:
            return r
        # v6.211-b — EL EJE DEL DASH ES VERTICAL EN PANTALLA: el ángulo del
        # vértice k es a = rot - π/2 + k·π/9 (rot=0): |sin(a)| mide cuán
        # VERTICAL es (1 = arriba/abajo, 0 = lateral). El estiramiento
        # sigue al EJE REAL, no al índice.
        a_ang = -math.pi / 2 + k * math.pi / 9
        v = abs(math.sin(a_ang))
        return r * (1 + estirada * 0.46 * v - estirada * 0.20 * (1 - v))

    # v6.211-b — EL FRAME DEL DASH SIN ANISOTROPÍA (la lección de las
    # cuatro iteraciones: estirar vértices rompía la cardinalidad — la
    # punta de arriba quedaba recortada por el Lanczos y las diagonales
    # la comían). El frame de vuelo es la MISMA estrella ROTADA 20°
    # (las puntas caen ENTRE los huecos del frame sereno: al alternar
    # la estrella PARECE girar al avanzar — el estroboscopio de la
    # casa). La velocidad la dibujan el rastro y las partículas.
    pts = vertices_estrella(cx, cy, r_ext, r_int,
        rotacion + (math.pi / 9 if estirada > 0 else 0.0))

    # 1) EL HALO GRANDE (la luz que IRRADIA — por debajo de todo)
    halo = [ (cx + (x - cx) * 1.28, cy + (y - cy) * 1.28) for x, y in pts ]
    d.polygon(halo, fill=(255, 224, 150, 46))

    # 2) EL CUERPO con degradé radial: se pinta en ANILLOS concéntricos
    #    del filo (oro hondo) al corazón (nieve)
    pasos = 14
    for s in range(pasos, 0, -1):
        f = s / pasos
        # el color VA del corazón blanco-oro (f pequeño) al filo
        t = f
        col = (
            int(255 - (255 - ORO_HONDO[0]) * t * 0.0),
            int(NIEVE[1] - (NIEVE[1] - ORO_HONDO[1]) * t),
            int(NIEVE[2] - (NIEVE[2] - ORO_HONDO[2]) * t),
            int(255 - 70 * t),
        )
        anillo = [ (cx + (x - cx) * f, cy + (y - cy) * f) for x, y in pts ]
        d.polygon(anillo, fill=col)

    # 3) EL FILO ARDIENTE (el contorno violeta-oro — la estrella ARDE)
    d.line(pts + [pts[0]], fill=VIOLETA + (235,), width=max(2, tam // 22))

    # 4) EL CORAZÓN DE NIEVE con su mini-destello de 4 puntas
    rc = tam * 0.16
    d.polygon([(cx, cy - rc), (cx + rc * 0.3, cy - rc * 0.3), (cx + rc, cy),
               (cx + rc * 0.3, cy + rc * 0.3), (cx, cy + rc),
               (cx - rc * 0.3, cy + rc * 0.3), (cx - rc, cy),
               (cx - rc * 0.3, cy - rc * 0.3)], fill=NIEVE + (255,))

    # 5) LAS PERLAS (las chispas en las 9 puntas — el polvo que anuncia
    #    el rastro de estrellitas)
    for k in range(0, 18, 2):
        x, y = pts[k]
        pr = tam * 0.030
        d.ellipse((x - pr, y - pr, x + pr, y + pr), fill=CELESTE + (240,))


def genera(tam, estirada=0.0):
    """El pipeline de la SFORJA: hdcuadrado (supersampling + Lanczos) +
    _glow (la luz IRRADIA, el píxel vive). La geometría se pinta en el
    LIENZO GRANDE (W×W) con todos los radios PROPORCIONALES a W: el
    Lanczos final baja la estrella EXACTA al cuadro de tam×tam."""
    def dibuja(d, W, H):
        pinta_estrella(d, W, H, W, estirada)
    img = sforja.hdcuadrado(dibuja, tam, tam, ss=sforza_ss())
    img = sforja._glow(img, radio_frac=0.02, alfa=110)
    return img


def guarda(img, nombre):
    img.save(f'{DESTINO}/{nombre}')
    print(f'  {nombre}: {img.size[0]}×{img.size[1]}')


def sforza_ss():
    # el supersampling de la casa para lienzos chicos (×8)
    return 8


if __name__ == '__main__':
    print('LA SFORJA FORJA LA ESTRELLA CARDINAL DE 9 PUNTAS:')
    guarda(genera(30), 'AndarEstelarItem.png')     # el ítem
    guarda(genera(22), 'AndarEstelarBuff.png')     # EL ICONO compartido de los buffs
    # EL CUERPO: la tira vertical (v6.214 — el juego espera UN archivo)
    sereno = genera(100)                           # frame 0: la estrella serena
    vuelo = genera(100, estirada=1.0)              # frame 1: el del DASH (rotada 20°)
    tira = Image.new('RGBA', (sereno.width, sereno.height + vuelo.height), (0, 0, 0, 0))
    tira.paste(sereno, (0, 0))
    tira.paste(vuelo, (0, sereno.height))
    guarda(tira, 'AndarEstelar_Montura_Back.png')
    # los dos archivos de un solo frame ya no los lee nadie
    for viejo in ('AndarEstelar_Montura.png', 'AndarEstelar_Montura_1.png'):
        ruta = f'{DESTINO}/{viejo}'
        if os.path.exists(ruta):
            os.remove(ruta)
            print(f'  (retirado {viejo})')
    print('LISTO — la montura tiene su piel.')
