#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# lamina_galeria_v6204.py — LA LÁMINA DE LA GALERÍA: un thumbnail de CADA
# efecto horneado (su primer frame con contenido) en una rejilla etiquetada
# por categoría, para ver los 244 de un vistazo. Emite PNG + un .txt con el
# índice de casillas.
# Uso: python3 -I tools/lamina_galeria_v6204.py <raíz_horneado> <salida.png> [columnas]
import json
import os
import sys

from PIL import Image, ImageDraw

raiz, salida = sys.argv[1], sys.argv[2]
cols = int(sys.argv[3]) if len(sys.argv) > 3 else 12
cat = json.load(open('/home/z/my-project/mod/tools/pixelfx_v6204/catalogo_sforja.json', encoding='utf-8'))

CASILLA, ETIQ, MARGEN = 96, 14, 10
fondo = (18, 12, 30)
texto = (196, 176, 226)

efectos = cat['efectos']
filas = (len(efectos) + cols - 1) // cols
W = MARGEN + cols * (CASILLA + MARGEN)
H = MARGEN + filas * (CASILLA + ETIQ + MARGEN)
im = Image.new('RGB', (W, H), fondo)
d = ImageDraw.Draw(im)
indice = []

for k, e in enumerate(efectos):
    c = os.path.join(raiz, e['id'].replace('/', '__'))
    tira = os.path.join(c, '%s_tira.png' % e['id'].split('/')[-1])
    if not os.path.exists(tira):
        continue
    t = Image.open(tira).convert('RGBA')
    w, h = e['tam']
    n = t.height // h
    # el primer frame con contenido
    mejor, mejor_px = 0, -1
    import numpy as np
    a = np.array(t)
    for i in range(min(n, 40)):
        px = int((a[i * h:(i + 1) * h][..., 3] > 8).sum())
        if px > mejor_px:
            mejor, mejor_px = i, px
    fr = t.crop((0, mejor * h, w, (mejor + 1) * h))
    k2 = min(CASILLA / w, (CASILLA) / h)
    fr = fr.resize((max(1, int(w * k2)), max(1, int(h * k2))), Image.NEAREST)
    x = MARGEN + (k % cols) * (CASILLA + MARGEN)
    y = MARGEN + (k // cols) * (CASILLA + ETIQ + MARGEN)
    # el fondo de la casilla: el violeta hondo de la casa
    d.rectangle([x - 2, y - 2, x + CASILLA + 1, y + CASILLA + 1], outline=(46, 28, 74))
    im.paste(fr, (x + (CASILLA - fr.width) // 2, y + (CASILLA - fr.height) // 2), fr)
    d.text((x, y + CASILLA + 1), e['id'].split('/')[-1][:16], fill=texto)
    indice.append('casilla %d (fila %d, columna %d): %s — %s (%s)' % (
        k + 1, k // cols + 1, k % cols + 1, e['id'], e['nombre'],
        'loop' if e['loop'] else 'una vez'))

im.save(salida)
with open(salida + '.txt', 'w', encoding='utf-8') as f:
    f.write('\n'.join(indice) + '\n')
print('%s (%d, %d) — %d efectos' % (salida, W, H, len(indice)))
