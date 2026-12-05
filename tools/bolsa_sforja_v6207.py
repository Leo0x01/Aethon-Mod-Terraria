#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# bolsa_sforja_v6207.py — EL SPRITE DE LA BOLSA DE LA SFORJA (v6.207).
#
# LA PETICIÓN: «las 11 armas deben ser entregadas al jugador en un bolsa
# apenas entra al mundo» — la bolsa necesita SU icono 30x30 en la paleta
# ORO de la casa (la de las armas de la galería pixelfx: #a06b16 #d19a2e
# #f2c455 #ffe08a #fff3c4 sobre el cuero #3d2408).
#
# El diseño sigue a las bolsas de la casa (BolsaSuperforja y hermanas): un
# SACO atado con cuerda, relleno de chispas doradas — pero ESTA lleva la
# ESTRELLA de la SForja grabada (la marca de la forja de la casa).
from PIL import Image, ImageDraw
import os

# LA PALETA ORO de la casa (sforja_pixelfx.PALETAS_CASA['oro'])
P8 = ['#1a0e04', '#3d2408', '#6b430c', '#a06b16', '#d19a2e', '#f2c455', '#ffe08a', '#fff3c4']


def hx(h):
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))


def main():
    W = H = 30
    im = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    cuero = hx(P8[1])       # #3d2408
    cuero_claro = hx(P8[3])  # #a06b16
    oro = hx(P8[5])         # #f2c455
    oro_claro = hx(P8[6])   # #ffe08a
    oro_max = hx(P8[7])     # #fff3c4
    sombra = hx(P8[0])      # #1a0e04

    # EL SACO: cuerpo redondeado de cuero (filas 12-27), cuello cerrado
    # (filas 6-11) con la cuerda dorada
    for y in range(12, 28):
        # el ancho del saco crece hasta la panza (y=20) y afina al pie
        if y < 20:
            mitad = 3 + (y - 12)          # 3..10
        else:
            mitad = max(4, 10 - (y - 20) * 1)  # 10..8
        cx = 14
        for x in range(cx - mitad, cx + mitad + 1):
            # borde: cuero claro a la izquierda (la luz), sombra a la derecha
            borde = (x == cx - mitad) or (x == cx + mitad) or y == 27
            color = cuero_claro if x == cx - mitad else (sombra if (x == cx + mitad or y == 27) else cuero)
            d.point((x, y), color + (255,))
    # el cuello del saco (más estrecho, filas 8-11)
    for y in range(8, 12):
        for x in range(11, 18):
            borde = x in (11, 17) or y == 11
            color = cuero_claro if x == 11 else (sombra if borde else cuero)
            d.point((x, y), color + (255,))
    # LA CUERDA DORADA (el lazo): fila 11, el brillo del oro
    for x in range(10, 19):
        d.point((x, 11), oro + (255,))
    d.point((9, 11), oro_claro + (255,)); d.point((19, 11), oro_claro + (255,))
    # el nudo
    d.point((13, 12), oro_claro + (255,)); d.point((15, 12), oro_claro + (255,))

    # LAS OREJAS DEL SACO (las dos puntas abiertas arriba de la cuerda)
    for (bx, direccion) in ((12, -1), (16, 1)):
        for i in range(4):
            d.point((bx + direccion * i, 8 - i), cuero + (255,))
            d.point((bx + direccion * i, 7 - i), cuero_claro + (255,))

    # LA ESTRELLA DE LA SFORJA grabada en el saco (la marca de la casa):
    # una estrella de 4 puntas + destello, en ORO
    cx, cy = 14, 19
    # el rombo central (cruz de 4 puntas)
    for r in range(1, 6):
        d.point((cx, cy - r), oro + (255,))          # punta arriba
        d.point((cx, cy + r), (hx(P8[4]) if r > 3 else oro) + (255,))  # abajo (más oscuro)
        d.point((cx - r, cy), oro + (255,))          # izquierda
        d.point((cx + r, cy), (hx(P8[4]) if r > 3 else oro) + (255,))  # derecha
    # las diagonales cortas (la estrella de 8 puntas de la forja)
    for r in range(1, 3):
        d.point((cx - r, cy - r), oro_claro + (255,))
        d.point((cx + r, cy - r), oro_claro + (255,))
        d.point((cx - r, cy + r), hx(P8[4]) + (255,))
        d.point((cx + r, cy + r), hx(P8[4]) + (255,))
    d.point((cx, cy), oro_max + (255,))              # el corazón: brillo máximo

    # LAS CHISPAS que se escapan del cuello (el polvo de la forja)
    for (x, y) in ((9, 5), (12, 3), (17, 4), (20, 6), (14, 2)):
        d.point((x, y), oro_claro + (255,))
    for (x, y) in ((10, 4), (18, 5)):
        d.point((x, y), oro_max + (255,))

    destino = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
                           'AethonMod', 'Content', 'Items', 'Bolsas', 'BolsaArmasSForja.png')
    im.save(destino)

    # QA de la casa: no en blanco, tamaño exacto
    L = im.convert('L')
    h = L.histogram()
    visibles = 1 - h[0] / sum(h)
    print('BolsaArmasSForja.png %dx%d · píxeles visibles %.0f%%' % (im.size[0], im.size[1], visibles * 100))
    assert im.size == (30, 30) and visibles > 0.3, 'el sprite salió vacío'
    print('→', destino)


if __name__ == '__main__':
    main()
