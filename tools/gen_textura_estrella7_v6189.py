#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# gen_textura_estrella7_v6189.py — LA ESTRELLITA DE 7 PUNTAS de la Quemadura del Vacío (v6.189).
#
# La letra: «a las partículas del debuff de quemadura del vacío dale forma de una pequeña
# estrellita de 7 puntas; actualmente su forma son círculos planos, así que serán pequeñas
# estrellitas de 7 puntas moradas con diferentes tonos de morado».
#
# Una textura BLANCA de 32×32 (7 puntas, borde antialias por supersample 16×, halo suave):
# el tinte del polvo (los tonos de morado) la colorea en el juego. El PolvoEstrellaVacio
# la dibuja él mismo en PreDraw (el patrón del PolvoVacioInvertido de la casa), así que la
# tira de 3 cuadros de vanilla no hace falta: UN cuadro.
#   python3 tools/gen_textura_estrella7_v6189.py
import os
import sys
import numpy as np
from PIL import Image

RUTA = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "AethonMod", "Content", "Dusts", "PolvoEstrellaVacio.png")
LADO = 32
SS = 16  # supersample


def estrella(lado=LADO, puntos=7, rext=13.0, rint=5.4, ss=SS, halo=True):
    n = lado * ss
    c = (n - 1) / 2.0
    y, x = np.mgrid[0:n, 0:n].astype(np.float64)
    dx, dy = x - c, y - c
    r = np.hypot(dx, dy)
    th = np.arctan2(dy, dx)
    # el radio de la estrella en cada ángulo: alternancia suave entre rext y rint (7 puntas).
    # rext/rint vienen en px de SALIDA; la rejilla es de ss× → se escalan.
    k = 0.5 + 0.5 * np.cos(th * puntos)                 # 1 en la punta, 0 en el valle
    k = k ** 1.6                                         # puntas afiladas
    r_borde = (rint + (rext - rint) * k) * ss
    alfa = np.clip((r_borde - r) / ss * 2.0 + 0.5, 0.0, 1.0)   # borde antialias de ~0.5 px
    # el cuerpo se desvanece un poco hacia las puntas (la estrella «brilla» desde el centro)
    cuerpo = alfa * (0.78 + 0.22 * np.clip(1.0 - r / (rext * ss), 0.0, 1.0))
    if halo:
        # halo suave: una gaussiana ancha (el resplandor morado alrededor) que llega
        # a CERO antes del borde de la textura (nunca un cuadrado visible)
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
    assert (a > 128).mean() > 0.12 and (a > 128).mean() < 0.45, "la estrella no tiene el cuerpo esperado"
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
    print("OK %s · %dx%d · núcleo alfa %d · cuerpo %.0f%% · puntas %d · %d B" % (
        os.path.relpath(RUTA), LADO, LADO, a.max(), 100 * (a > 128).mean(), puntas, os.path.getsize(RUTA)))


if __name__ == "__main__":
    main()
