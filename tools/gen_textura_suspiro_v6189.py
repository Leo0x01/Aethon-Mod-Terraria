#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
gen_textura_suspiro_v6189.py — EL ICONO DEL SUSPIRO DEL CRISTAL (v6.189).

LA LETRA: «crea una nueva arma simple que dispare el mismo proyectil basico
que el grimorio del eterno, pero para esta nueva arma crea un efecto de
sonido al disparar…». El arma nació sin cara y tML NO carga el mod (R11: todo
nombre de clase nuevo va con su .png del MISMO nombre, junto al .cs).

EL ICONO: un cristal hexagonal violeta (la estrella del Grimorio es violeta
de corazón claro) con un destello blanco de cuatro puntas (R2: el destello
nace con degradado monotónico — núcleo gaussiano, rayos que se afinan hasta
0 y un halo gaussiano; jamás un círculo plano). Cinco facetas (la punta, las
dos caras laterales, la cara frontal y la base) con el violeta que va de la
luz (arriba-izquierda) a la sombra (derecha).

TÉCNICA: se dibuja a 8× (256×256) y se reduce a 32×32 con LANCZOS en alfa
PREMULTIPLICADA (la reducción canal por canal en alfa recta deja flecos
oscuros en el borde); luego se des-premultiplica. El borde queda transparente
y el cuerpo dentro de los 26×30 px del hitbox del ítem.

  python3 tools/gen_textura_suspiro_v6189.py   dibuja + verifica por histograma
"""
import os
import sys

import numpy as np
from PIL import Image

AQUI = os.path.dirname(os.path.abspath(__file__))
RUTA = os.path.normpath(os.path.join(AQUI, "..", "AethonMod", "Content", "Weapons", "Suspiro", "SuspiroDelCristal.png"))
S, SS = 32, 8
N = S * SS

# ─── la geometría en el espacio de 32 px (x → derecha, y → abajo) ───
HEX = [(16.0, 1.5), (25.0, 10.0), (25.0, 22.0), (16.0, 30.5), (7.0, 22.0), (7.0, 10.0)]
A, B = (12.5, 4.8), (19.5, 4.8)          # donde el borde superior corta la cara frontal
A2, B2 = (12.5, 27.2), (19.5, 27.2)      # … y el inferior
V0, V1, V2, V3, V4, V5 = HEX
FACETAS = [                              # (polígono, color RGB)
    ([V0, A, B],        (205, 165, 255)),   # la punta: recibe la luz
    ([V5, A, A2, V4],   (160, 100, 240)),   # cara izquierda
    ([A, B, B2, A2],    (118, 62, 212)),    # cara frontal
    ([V1, V2, B2, B],   (72, 34, 150)),     # cara derecha: la sombra
    ([V3, A2, B2],      (95, 45, 180)),     # la base
]
CONTORNO = (228, 205, 255)               # el filo del cristal
DESTELLO = (14.5, 10.5)                  # sobre la cara frontal, arriba a la izquierda
RAYO, NUCLEO, HALO = 5.0, 0.75, 2.0      # px


def _orientada(pol):
    v = np.array(pol, dtype=np.float64) * SS
    area = sum(v[i][0] * v[(i + 1) % len(v)][1] - v[(i + 1) % len(v)][0] * v[i][1] for i in range(len(v)))
    return v, (1.0 if area > 0 else -1.0)


def mascara(pol):
    """Dentro del polígono convexo (muestra al centro de cada píxel 8×)."""
    v, sgn = _orientada(pol)
    x, y = np.meshgrid(np.arange(N) + 0.5, np.arange(N) + 0.5)
    m = np.ones((N, N), dtype=bool)
    for i in range(len(v)):
        p, q = v[i], v[(i + 1) % len(v)]
        m &= (sgn * ((q[0] - p[0]) * (y - p[1]) - (q[1] - p[1]) * (x - p[0])) >= 0)
    return m


def distancia_borde(pol):
    """Distancia con signo al borde del polígono convexo: positiva dentro, en px."""
    v, sgn = _orientada(pol)
    x, y = np.meshgrid(np.arange(N) + 0.5, np.arange(N) + 0.5)
    d = np.full((N, N), 1e9)
    for i in range(len(v)):
        p, q = v[i], v[(i + 1) % len(v)]
        L = np.hypot(q[0] - p[0], q[1] - p[1])
        d = np.minimum(d, sgn * ((q[0] - p[0]) * (y - p[1]) - (q[1] - p[1]) * (x - p[0])) / L)
    return d / SS


def dibujar():
    x, y = np.meshgrid(np.arange(N) / SS, np.arange(N) / SS)   # en px de 32
    rgb = np.zeros((N, N, 3))
    alfa = np.zeros((N, N))
    dentro = np.zeros((N, N), dtype=bool)
    for pol, col in FACETAS:
        m = mascara(pol)
        rgb[m] = col
        dentro |= m
    # EL BRILLO del vidrio: una banda diagonal suave (gaussiana → monotónica) sobre la cara frontal
    u = (x - 12.5) - (y - 8.0) * 0.77
    brillo = 55.0 * np.exp(-(u ** 2) / (2 * 2.2 ** 2)) * mascara(FACETAS[2][0])
    rgb += brillo[:, :, None]
    # EL FILO: 1 px de contorno claro dentro del borde (peso lineal, sin escalón)
    d = distancia_borde(HEX)
    w = np.clip(1.0 - d, 0.0, 1.0) * dentro
    rgb = rgb * (1 - w[:, :, None]) + np.array(CONTORNO) * w[:, :, None]
    alfa[dentro] = 1.0
    # EL DESTELLO de cuatro puntas: núcleo + halo gaussianos, rayos que se afinan hasta 0
    dx, dy = np.abs(x - DESTELLO[0]), np.abs(y - DESTELLO[1])
    r2 = (x - DESTELLO[0]) ** 2 + (y - DESTELLO[1]) ** 2

    def rayo(dist, across):
        k = np.clip(1.0 - dist / RAYO, 0.0, 1.0)
        ancho = 0.45 * k + 0.08
        return (k ** 2) * np.exp(-((across / ancho) ** 2)) * (dist < RAYO)

    s = np.maximum(np.maximum(rayo(dx, dy), rayo(dy, dx)),
                   np.exp(-r2 / (2 * NUCLEO ** 2)) + 0.35 * np.exp(-r2 / (2 * HALO ** 2)))
    s = np.clip(s, 0.0, 1.0)
    rgb = rgb * (1 - s[:, :, None]) + 255.0 * s[:, :, None]
    alfa = np.maximum(alfa, s * 0.85)
    return np.clip(rgb, 0, 255) / 255.0, alfa


def reducir(rgb, alfa):
    """LANCZOS 256→32 en alfa premultiplicada; después se des-premultiplica."""
    def r(a):
        return np.asarray(Image.fromarray(a.astype(np.float32), mode="F").resize((S, S), Image.LANCZOS), dtype=np.float64)
    a = np.clip(r(alfa), 0, 1)
    pre = np.stack([r(rgb[:, :, c] * alfa) for c in range(3)], axis=2)
    rgb32 = np.where(a[:, :, None] > 1e-6, pre / np.maximum(a[:, :, None], 1e-6), 0.0)
    return np.clip(rgb32, 0, 1), a


def main():
    rgb, alfa = reducir(*dibujar())
    rgba = np.dstack([np.round(rgb * 255), np.round(alfa * 255)]).astype(np.uint8)
    os.makedirs(os.path.dirname(RUTA), exist_ok=True)
    Image.fromarray(rgba, mode="RGBA").save(RUTA)

    # ─── la verificación por histograma sobre el PNG REAL ───
    im = Image.open(RUTA)
    a = np.asarray(im.convert("RGBA"))
    al, c = a[:, :, 3], a[:, :, :3].astype(np.float64)
    cuerpo = al >= 128
    núcleo = al >= 200
    anillo = np.concatenate([al[0], al[-1], al[:, 0], al[:, -1]])
    fr_cuerpo = cuerpo.mean()
    fr_nucleo = núcleo.mean()
    blanco = ((c.min(axis=2) >= 240) & (al >= 200)).sum()
    medio = c[cuerpo].mean(axis=0)
    violeta = medio[2] > medio[0] > medio[1]
    ok = (im.size == (S, S) and im.mode == "RGBA" and 0.12 <= fr_cuerpo <= 0.45 and fr_nucleo >= 0.10
          and int(al[16, 16]) >= 200 and anillo.max() < 16 and blanco >= 1 and violeta)
    print("ICONO %s %s %s %s · cuerpo %.1f %% (12–45) · núcleo alfa≥200 %.1f %% · centro alfa %d · "
          "borde alfa máx %d · px blancos %d · color medio RGB (%.0f, %.0f, %.0f) violeta %s" % (
              "✔" if ok else "✘", os.path.relpath(RUTA), im.size, im.mode, fr_cuerpo * 100, fr_nucleo * 100,
              int(al[16, 16]), int(anillo.max()), int(blanco), *medio, violeta))
    print("VEREDICTO ICONO: %s" % ("✔ el cristal tiene cara (32×32 RGBA, cuerpo sólido, borde transparente)" if ok else "✘ revisar"))
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
