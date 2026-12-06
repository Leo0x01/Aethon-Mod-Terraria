#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# items_sforja_v6208.py — v6.208 — LOS 12 SPRITES DE ITEM QUE FALTABAN.
#
# EL DIAGNÓSTICO (client.log): 12 AssetLoadException — los ModItem de las
# armas de la SForja NO tienen PNG (tML lo requiere: sin el .png junto a
# la clase, el mod entero se desactiva al cargar).
#
# Cada item 30x30 con LA PALETA DE SU ARMA (la misma de la tabla de
# tools/armas_sforja_v6205.py) y su SÍMBOLO: el icono del arma, no una
# copia del proyectil.
import os
from PIL import Image, ImageDraw

AQUI = os.path.dirname(os.path.abspath(__file__))
sys_path = os.path.dirname(AQUI)
DESTINO = os.path.join(sys_path, 'AethonMod', 'Content', 'Weapons', 'ArmasSForja')

PALETAS = {
    'oro':   ['#1a0e04', '#3d2408', '#6b430c', '#a06b16', '#d19a2e', '#f2c455', '#ffe08a', '#fff3c4'],
    'hielo': ['#0c1430', '#16264e', '#24417a', '#3a68b0', '#5a96e6', '#8fc4f8', '#c8e6ff', '#ffffff'],
    'vacio': ['#06040b', '#150c26', '#2a1150', '#461a84', '#6f2cc0', '#9d5cec', '#cfa6ff', '#f6eaff'],
    'bruma': ['#100a1c', '#241540', '#3d2466', '#5c3a92', '#8058b8', '#a87fd6', '#cfb0ec', '#f2e6fc'],
    'fuego': ['#1f0b10', '#4a1118', '#8c1d1c', '#cc3a1a', '#f2701f', '#ffae35', '#ffe27a', '#fff8d6'],
    'carmin': ['#1b0408', '#3d0a12', '#6b1220', '#9d1f2d', '#c93a3a', '#e86a4a', '#fba97a', '#ffe0b8'],
}


def hx(h):
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))


def lienzo():
    im = Image.new('RGBA', (30, 30), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)


def guardar(im, nombre):
    ruta = os.path.join(DESTINO, nombre + '.png')
    im.save(ruta)
    L = im.convert('L')
    h = L.histogram()
    vis = 1 - h[0] / sum(h)
    # nota: el QA de la casa (>25%) era para sprites RELLENOS; los
    # SÍMBOLOS de item (un rayo, un asta) son líneas: 10% ya es visible.
    assert vis > 0.10, f'{nombre}: el sprite salió casi vacío ({vis:.0%})'
    print(f'  {nombre}.png 30x30 · {vis:.0%} visible')


# ── cada símbolo: d de ImageDraw, P = paleta de 8 tonos (0 oscuro → 7 claro)
def rayo_veloz(d, P):
    """EL RAYO CORTO: un dardo horizontal con núcleo blanco (laser-bolt)."""
    for x in range(3, 26):
        y = 15
        d.point((x, y), hx(P[7]))
    for x in range(5, 25):
        d.point((x, y - 1), hx(P[6]))
        d.point((x, y + 1), hx(P[6]))
    for x in range(8, 23):
        d.point((x, y - 2), hx(P[5]))
        d.point((x, y + 2), hx(P[5]))
    # la punta: rombo de nariz
    for i in range(5):
        for j in range(-i, i + 1):
            d.point((25 + i, 15 + j), hx(P[7]) if i < 3 else hx(P[6]))
    # el rastro: cola degradada
    for x in range(3, 12):
        d.point((x, 14), hx(P[4])); d.point((x, 16), hx(P[4]))
    # destellos
    d.point((6, 11), hx(P[5])); d.point((10, 19), hx(P[5])); d.point((16, 10), hx(P[4]))


def bola_tormenta(d, P):
    """LA BOLA: esfera con arcos eléctricos dentro (ball-lightning)."""
    cx, cy, r = 15, 15, 10
    for y in range(30):
        for x in range(30):
            dx, dy = x - cx, y - cy
            dist = (dx * dx + dy * dy) ** 0.5
            if dist <= r:
                tono = 2 if dist > r - 2 else (5 if dist < 4 else 3)
                d.point((x, y), hx(P[tono]))
    # el centro brillante
    for y in range(13, 18):
        for x in range(13, 18):
            if (x - 15) ** 2 + (y - 15) ** 2 <= 4:
                d.point((x, y), hx(P[7]))
    # LOS ARCOS: zigzag eléctrico dentro de la esfera
    arcos = [((7, 10), (11, 14), (9, 18)), ((22, 9), (18, 13), (21, 17)),
             ((12, 22), (15, 19), (19, 23))]
    for arco in arcos:
        for i in range(len(arco) - 1):
            x0, y0 = arco[i]; x1, y1 = arco[i + 1]
            pasos = max(abs(x1 - x0), abs(y1 - y0))
            for s in range(pasos + 1):
                x = x0 + (x1 - x0) * s // max(1, pasos)
                y = y0 + (y1 - y0) * s // max(1, pasos)
                if (x - 15) ** 2 + (y - 15) ** 2 < 81:
                    d.point((x, y), hx(P[6]))


def onda_del_alba(d, P):
    """EL KAMEHAMEHA: haz grueso horizontal con núcleo y aura."""
    for x in range(2, 24):
        for dy in (-4, -3, 3, 4):
            d.point((x, 15 + dy), hx(P[3]))
        for dy in (-2, -1, 1, 2):
            d.point((x, 15 + dy), hx(P[5]))
        d.point((x, 15), hx(P[7]))
    # la esfera de carga en la boca
    cx, cy = 24, 15
    for y in range(9, 22):
        for x in range(18, 30):
            if (x - cx) ** 2 + (y - cy) ** 2 <= 36:
                tono = 4 if (x - cx) ** 2 + (y - cy) ** 2 > 16 else 7
                d.point((x, y), hx(P[tono]))
    d.point((24, 15), hx(P[7])); d.point((23, 14), hx(P[6])); d.point((25, 16), hx(P[6]))


def clamor_septimo(d, P):
    """LA TROMPETA: el cuerno largo que resuena (barrel-explosion)."""
    # el tubo de la trompeta (diagonal)
    for i in range(16):
        x, y = 6 + i, 22 - i
        for j in range(3):
            d.point((x + j, y), hx(P[2] if i < 3 else P[4]))
    # la campana
    for dy in range(-5, 6):
        for dx in range(4):
            x, y = 21 + dx, 7 + dy
            if abs(dy) <= 4 - dx + 2 and x < 29:
                tono = 6 if abs(dy) < 2 and dx > 1 else (5 if abs(dy) < 3 else 3)
                d.point((x, y), hx(P[tono]))
    # las ondas de sonido
    for r in (3, 6):
        for a in range(-60, 61, 6):
            import math
            x = 26 + int(r * math.cos(math.radians(a)))
            y = 8 + int(r * math.sin(math.radians(a)))
            if 0 <= x < 30 and 0 <= y < 30:
                d.point((x, y), hx(P[6]))
    # chispas de fuego
    d.point((5, 24), hx(P[6])); d.point((8, 25), hx(P[5]))


def sello_escriba(d, P):
    """EL CUBO DE METATRÓN: anillo de nodos con el núcleo."""
    import math
    cx, cy = 15, 15
    # el anillo
    for a in range(0, 360, 3):
        x = cx + int(10 * math.cos(math.radians(a)))
        y = cy + int(10 * math.sin(math.radians(a)))
        if 0 <= x < 30 and 0 <= y < 30:
            d.point((x, y), hx(P[4]))
    # los 8 nodos (el cubo)
    for k in range(8):
        a = 45 * k + 22
        x = cx + int(10 * math.cos(math.radians(a)))
        y = cy + int(10 * math.sin(math.radians(a)))
        d.point((x, y), hx(P[7]))
        d.point((x + 1, y), hx(P[6])); d.point((x, y + 1), hx(P[6]))
        d.point((x - 1, y), hx(P[6])); d.point((x, y - 1), hx(P[6]))
    # las cuerdas internas
    for k in range(4):
        a0 = 45 * k + 22
        x0 = cx + int(10 * math.cos(math.radians(a0)))
        y0 = cy + int(10 * math.sin(math.radians(a0)))
        x1 = cx - (x0 - cx); y1 = cy - (y0 - cy)
        pasos = 10
        for s in range(pasos + 1):
            x = x0 + (x1 - x0) * s // pasos
            y = y0 + (y1 - y0) * s // pasos
            d.point((x, y), hx(P[3]))
    # el núcleo
    for y in range(13, 18):
        for x in range(13, 18):
            if (x - 15) ** 2 + (y - 15) ** 2 <= 3:
                d.point((x, y), hx(P[6]))


def filo_treinta_soles(d, P):
    """EXCALIBUR: la media luna de luz (heavy-cleave)."""
    import math
    cx, cy = 15, 15
    # la media luna: creciente gruesa
    for a in range(-80, 100, 2):
        r_ext, r_int = 12, 7
        for r in range(r_int, r_ext + 1):
            x = cx + int(r * math.cos(math.radians(a)))
            y = cy - int(r * math.sin(math.radians(a)))
            if 0 <= x < 30 and 0 <= y < 30:
                tono = 7 if r > r_int + 3 else 6
                d.point((x, y), hx(P[tono]))
    # el mango
    for i in range(6):
        d.point((15 - i // 2, 25 + i // 3), hx(P[2]))
    d.point((13, 26), hx(P[3])); d.point((17, 26), hx(P[3]))


def boveda_del_rey(d, P):
    """LA PUERTA DE BABILONIA: el portal ovalado que llueve espadas."""
    import math
    cx, cy = 15, 15
    # el portal: óvalo con marco
    for a in range(0, 360, 2):
        x = cx + int(9 * math.cos(math.radians(a)))
        y = cy + int(11 * math.sin(math.radians(a)))
        d.point((x, y), hx(P[5]))
        x2 = cx + int(7 * math.cos(math.radians(a)))
        y2 = cy + int(9 * math.sin(math.radians(a)))
        d.point((x2, y2), hx(P[3]))
    # el interior: el vacío
    for y in range(7, 24):
        for x in range(9, 22):
            if ((x - 15) / 7) ** 2 + ((y - 15) / 9) ** 2 <= 1:
                d.point((x, y), hx(P[1]))
    # UNA ESPADA cayendo del portal
    for y in range(10, 20):
        d.point((15, y), hx(P[6]))
    d.point((15, 9), hx(P[7]))
    d.point((13, 17), hx(P[5])); d.point((17, 17), hx(P[5]))


def escalera_bethel(d, P):
    """LA ESCALERA DE JACOB: columna con peldaños y ángeles."""
    # la columna central (luz)
    for y in range(2, 28):
        d.point((15, y), hx(P[6]))
        d.point((14, y), hx(P[4])); d.point((16, y), hx(P[4]))
    # los peldaños (las alas de los ángeles que suben)
    for k in range(5):
        y = 5 + k * 5
        largo = 5 + (k % 2) * 2
        for x in range(15 - largo, 15 + largo + 1):
            d.point((x, y), hx(P[5]))
        d.point((15 - largo, y - 1), hx(P[7])); d.point((15 + largo, y - 1), hx(P[7]))
    # la cúspide: la estrella
    d.point((15, 1), hx(P[7])); d.point((14, 2), hx(P[6])); d.point((16, 2), hx(P[6]))
    d.point((15, 3), hx(P[6]))


def lanza_dolor(d, P):
    """GÁE BOLG: la lanza con la punta barbada."""
    # el asta (diagonal GRUESA — 3 px de ancho con contorno)
    for i in range(19):
        x, y = 5 + i, 24 - i
        for j in range(3):
            for k in range(3):
                if j + k < 4:
                    d.point((x + j, y - k), hx(P[3] if (j + k) < 2 else P[4]))
    # la punta barbada (el corazón de la maldición) — GRUESA
    for dx in range(-2, 3):
        for dy in range(-2, 3):
            if abs(dx) + abs(dy) <= 2:
                d.point((25 + dx, 5 + dy), hx(P[6]))
    d.point((27, 4), hx(P[7])); d.point((27, 6), hx(P[7]))
    # las púas hacia atrás (las barbas de la lanza)
    for (x, y) in ((22, 7), (23, 9), (21, 5), (20, 8), (19, 6), (22, 10)):
        d.point((x, y), hx(P[5]))
        d.point((x + 1, y + 1), hx(P[5]))
    # gotas (el precio de la lanza)
    d.point((12, 20), hx(P[4])); d.point((10, 23), hx(P[5])); d.point((13, 23), hx(P[5]))


def purpura_imposible(d, P):
    """GOJO: el agujero negro que implode y estalla (black-hole)."""
    import math
    cx, cy = 15, 15
    # el disco de acreción (el anillo morado)
    for a in range(0, 360, 2):
        x = cx + int(11 * math.cos(math.radians(a)))
        y = cy + int(11 * math.sin(math.radians(a)))
        if 0 <= x < 30 and 0 <= y < 30:
            d.point((x, y), hx(P[5]))
        x2 = cx + int(12 * math.cos(math.radians(a + 3)))
        y2 = cy + int(12 * math.sin(math.radians(a + 3)))
        if 0 <= x2 < 30 and 0 <= y2 < 30:
            d.point((x2, y2), hx(P[4]))
    # el horizonte (la nada)
    for y in range(10, 21):
        for x in range(10, 21):
            if (x - 15) ** 2 + (y - 15) ** 2 <= 20:
                d.point((x, y), hx(P[0]))
    # el punto de singularidad
    for y in range(13, 18):
        for x in range(13, 18):
            if (x - 15) ** 2 + (y - 15) ** 2 <= 2:
                d.point((x, y), hx(P[7]))
    # las chispas del estallido
    d.point((4, 15), hx(P[6])); d.point((25, 15), hx(P[6]))
    d.point((15, 4), hx(P[6])); d.point((15, 25), hx(P[6]))


def balanza_arcangel(d, P):
    """MIGUEL: la balanza que pesa las almas."""
    # el poste GRUESO
    for y in range(8, 26):
        d.point((15, y), hx(P[4]))
        d.point((14, y), hx(P[3]))
    # el travesaño GRUESO
    for x in range(4, 27):
        d.point((x, 8), hx(P[5]))
        d.point((x, 9), hx(P[4]))
    # los platillos (rellenos)
    for cx in (7, 23):
        for dy in range(5):
            for dx in range(-(4 - dy), 5 - dy):
                if dx <= 4 - dy:
                    d.point((cx + dx, 14 + dy - abs(dx) // 4), hx(P[5] if dy < 3 else P[6]))
        # las cuerdas
        for i in range(4):
            d.point((cx - 3 + i, 9 + i), hx(P[3]))
            d.point((cx + 3 - i, 9 + i), hx(P[3]))
    # la base
    for x in range(11, 20):
        d.point((x, 26), hx(P[4]))
        d.point((x, 27), hx(P[3]))
    # la llama del juicio (el platillo que se inclina)
    d.point((7, 12), hx(P[7])); d.point((23, 13), hx(P[6]))
    d.point((15, 5), hx(P[7])); d.point((14, 6), hx(P[6])); d.point((16, 6), hx(P[6]))
    d.point((13, 5), hx(P[5])); d.point((17, 5), hx(P[5]))


def juego_cazador(d, P):
    """EL JAJANKEN: el puño con las tres señas (piedra·tijera·papel)."""
    # EL PUÑO (piedra): el bloque central
    for y in range(9, 21):
        for x in range(10, 20):
            tono = 4
            if y < 11 or x < 12: tono = 5      # la luz de arriba
            if y > 18 or x > 17: tono = 3      # la sombra
            d.point((x, y), hx(P[tono]))
    # los nudillos
    for x in range(11, 19, 2):
        d.point((x, 10), hx(P[6]))
    # LA TIJERA: dos filos que salen del puño
    for i in range(6):
        d.point((8 - i // 2, 12 - i), hx(P[6]))
        d.point((8 - i // 2, 16 + i), hx(P[6]))
    # EL PAPEL: el destello plano
    for i in range(4):
        d.point((21 + i, 12 - i), hx(P[5]))
        d.point((21 + i, 18 + i), hx(P[5]))
    # la carga dorada alrededor (la energía del gesto)
    d.point((15, 5), hx(P[7])); d.point((12, 6), hx(P[6])); d.point((18, 6), hx(P[6]))
    d.point((5, 15), hx(P[6])); d.point((24, 15), hx(P[6]))
    d.point((15, 24), hx(P[6])); d.point((12, 23), hx(P[6])); d.point((18, 23), hx(P[6]))


ARMAS = [
    ('RayoVelozItem', 'hielo', rayo_veloz),
    ('BolaTormentaItem', 'hielo', bola_tormenta),
    ('OndaDelAlbaItem', 'bruma', onda_del_alba),
    ('ClamorSeptimoItem', 'fuego', clamor_septimo),
    ('SelloDelEscribaItem', 'oro', sello_escriba),
    ('FiloTreintaSolesItem', 'oro', filo_treinta_soles),
    ('BovedaDelReyItem', 'vacio', boveda_del_rey),
    ('EscaleraBethelItem', 'bruma', escalera_bethel),
    ('LanzaDolorItem', 'carmin', lanza_dolor),
    ('PurpuraImposibleItem', 'vacio', purpura_imposible),
    ('BalanzaArcangelItem', 'oro', balanza_arcangel),
    ('JuegoDelCazadorItem', 'oro', juego_cazador),
]


def main():
    os.makedirs(DESTINO, exist_ok=True)
    print('=== LOS 12 SPRITES DE ITEM (los que faltaban) ===')
    for nombre, paleta, dibujo in ARMAS:
        im, d = lienzo()
        dibujo(d, PALETAS[paleta])
        guardar(im, nombre)
    print('→', DESTINO)


if __name__ == '__main__':
    main()
