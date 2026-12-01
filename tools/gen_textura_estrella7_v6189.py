#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# gen_textura_estrella7_v6189.py — LA ESTRELLITA DE 7 PUNTAS de la Quemadura del Vacío.
#
# La letra (v6.189): «a las partículas del debuff de quemadura del vacío dale forma de una
# pequeña estrellita de 7 puntas; actualmente su forma son círculos planos, así que serán
# pequeñas estrellitas de 7 puntas moradas con diferentes tonos de morado».
#
# La letra (v6.190): «se ve un circulo plano con la estrellita de 7 puntas dentro, debes
# quitar el circulo plano y solo dejar la estrellita de 7 puntas» — el HALO gaussiano de la
# v6.189 rellenaba el disco alrededor de la estrella y se veía como un círculo plano:
# ELIMINADO. La estrella además se afila (brazos finos) para que al radio 8 solo las
# PUNTAS tengan alfa (la puerta de abajo).
#
# Una textura BLANCA de 32×32 (7 puntas, borde antialias por supersample 16×, SIN halo):
# el tinte del polvo (los tonos de morado) la colorea en el juego. El PolvoEstrellaVacio
# la dibuja él mismo en PreDraw (el patrón del PolvoVacioInvertido de la casa), así que la
# tira de 3 cuadros de vanilla no hace falta: UN cuadro.
#   python3 tools/gen_textura_estrella7_v6189.py
import math
import os
import sys
import numpy as np
from PIL import Image

RUTA = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "AethonMod", "Content", "Dusts", "PolvoEstrellaVacio.png")
LADO = 32
SS = 16  # supersample


def estrella(lado=LADO, puntos=7, rext=13.0, rint=2.6, ss=SS, halo=False):
    # v6.190 — HALO ELIMINADO (por defecto) + BRAZOS AFINADOS: la letra del dueño
    # «se ve un circulo plano con la estrellita de 7 puntas dentro, debes quitar
    # el circulo plano y solo dejar la estrellita de 7 puntas» — el halo gaussiano
    # (la antigua `g = np.exp(...)*0.28`) llenaba el disco alrededor de la estrella
    # (19/24 muestras al radio 8): ESO era el círculo plano. Sin halo queda la
    # estrella sola; y con rint 5.4→2.6 y el afilado k**1.6→k**10 los brazos se
    # estrechan (el radio 8 solo lo cruzan las SIETE puntas: ≤ 7/24 muestras).
    n = lado * ss
    c = (n - 1) / 2.0
    y, x = np.mgrid[0:n, 0:n].astype(np.float64)
    dx, dy = x - c, y - c
    r = np.hypot(dx, dy)
    th = np.arctan2(dy, dx)
    # el radio de la estrella en cada ángulo: alternancia suave entre rext y rint (7 puntas).
    # rext/rint vienen en px de SALIDA; la rejilla es de ss× → se escalan.
    k = 0.5 + 0.5 * np.cos(th * puntos)                 # 1 en la punta, 0 en el valle
    k = k ** 10                                          # puntas MUY afiladas (brazos finos)
    r_borde = (rint + (rext - rint) * k) * ss
    alfa = np.clip((r_borde - r) / ss * 2.0 + 0.5, 0.0, 1.0)   # borde antialias de ~0.5 px
    # el cuerpo se desvanece un poco hacia las puntas (la estrella «brilla» desde el centro)
    cuerpo = alfa * (0.78 + 0.22 * np.clip(1.0 - r / (rext * ss), 0.0, 1.0))
    if halo:
        # DEPRECATED v6.190 — NO USAR: el halo gaussiano ES el «círculo plano»
        # que el dueño mandó quitar (se conserva solo como referencia histórica).
        g = np.exp(-(r / (rext * ss * 0.95)) ** 2) * 0.28
        g *= np.clip(((lado * 0.5 - 1.6) * ss - r) / (3.0 * ss), 0.0, 1.0)
        cuerpo = 1.0 - (1.0 - cuerpo) * (1.0 - g)
    img = np.zeros((n, n, 4), dtype=np.float64)
    img[..., :3] = 1.0
    img[..., 3] = cuerpo
    im = Image.fromarray(np.ascontiguousarray(img * 255 + 0.5).astype(np.uint8))
    return im.resize((lado, lado), Image.LANCZOS)


def main():
    im = estrella()
    os.makedirs(os.path.dirname(os.path.abspath(RUTA)), exist_ok=True)
    im.save(RUTA, "PNG")
    # la puerta: existe, 32×32 RGBA, no vacía, con transparencia de verdad y un núcleo opaco
    chk = Image.open(RUTA).convert("RGBA")
    a = np.asarray(chk)[..., 3]
    assert chk.size == (LADO, LADO), chk.size
    assert a.max() >= 200, "sin núcleo opaco"
    assert a[0, :].max() == 0 and a[:, 0].max() == 0, "borde no transparente"
    assert (a > 128).mean() > 0.08 and (a > 128).mean() < 0.45, "la estrella no tiene el cuerpo esperado"
    # v6.190 — LA LETRA: «se ve un circulo plano con la estrellita de 7 puntas
    # dentro, debes quitar el circulo plano y solo dejar la estrellita de 7
    # puntas». LA PUERTA CONTRA EL CÍRCULO PLANO: 24 muestras ANGULARES
    # (bilineales, sin jitter de redondeo) al radio 8 del centro; solo las
    # PUNTAS pueden tener alfa>40 (≤ 7 de 24). Con el halo antiguo eran 19/24
    # — el círculo plano.
    con_alfa = 0
    for t in range(24):
        px = 15.5 + 8.0 * math.cos(t * math.pi / 12.0)
        py = 15.5 + 8.0 * math.sin(t * math.pi / 12.0)
        x0, y0 = int(math.floor(px)), int(math.floor(py))
        fx, fy = px - x0, py - y0
        x1, y1 = min(x0 + 1, LADO - 1), min(y0 + 1, LADO - 1)
        v = (a[y0, x0] * (1 - fx) * (1 - fy) + a[y0, x1] * fx * (1 - fy) +
             a[y1, x0] * (1 - fx) * fy + a[y1, x1] * fx * fy)
        if v > 40:
            con_alfa += 1
    assert con_alfa <= 7, "el círculo plano sigue ahí: %d/24 muestras con alfa>40 al radio 8 (máx 7)" % con_alfa
    # 7 puntas: el perfil angular del anillo r∈[6,12.5] en 72 casillas (máximo por casilla)
    # → los tramos «llenos» (≥ 60 % del núcleo) con envoltura circular deben ser SIETE.
    yy, xx = np.mgrid[0:LADO, 0:LADO]
    rr = np.hypot(yy - 15.5, xx - 15.5)
    th = np.arctan2(yy - 15.5, xx - 15.5)
    sel = (rr >= 6) & (rr <= 12.5)
    bins = ((th[sel] + np.pi) / (2 * np.pi) * 72).astype(int) % 72
    perfil = np.array([a[sel][bins == b].max() if (bins == b).any() else 0 for b in range(72)], dtype=float)
    lleno = perfil >= 0.6 * perfil.max()
    # rotar para que el arranque no caiga dentro de un tramo (envoltura)
    inicio = int(np.argmin(lleno.astype(int))) if not lleno.all() else 0
    l = np.roll(lleno, -inicio)
    puntas = int(np.sum(l & ~np.concatenate([[False], l[:-1]])))
    assert puntas == 7, "la estrella no tiene 7 puntas (puntas=%d)" % puntas
    print("OK %s · %dx%d · núcleo alfa %d · cuerpo %.0f%% · puntas %d · radio 8: %d/24 con alfa>40 · %d B" % (
        os.path.relpath(RUTA), LADO, LADO, a.max(), 100 * (a > 128).mean(), puntas, con_alfa, os.path.getsize(RUTA)))


if __name__ == "__main__":
    main()
