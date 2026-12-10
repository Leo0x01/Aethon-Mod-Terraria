#!/usr/bin/env python3
"""silueta_v6217.py — La silueta LUMINOSA del destello de la montura (v6.217).

Lee el SoftGlow procedural real del mod y apila, radio a radio, TODOS los
quads del DestelloAethon.Dibujar (las seis secciones, al latido medio) tal
como el juego los pinta en aditivo. Entrega:
  · hasta qué radio la luz del cuerpo SATURA (blanco pleno: ahí un anillo
    aditivo encima YA NO SE VE),
  · desde qué radio la luz cae por debajo de un umbral (el fin visible del
    destello),
para elegir el R de los DOS ANILLOS RÚNICOS de la montura de manera que
ORBITEN visibles alrededor del destello.

Además calcula la geometría de los dos primeros aros del sistema de los
Soles Rúnicos (SigiloLib.SistemaAnillos, tier 2) para varios R candidatos,
y la distancia de cada aro al centro (su paso más corto).

Uso: python3 -I scripts/silueta_v6217.py
"""
import math
import sys

from PIL import Image

RAIZ = sys.argv[1] if len(sys.argv) > 1 else "/home/z/my-project/mod/Aethon-Mod-Terraria/AethonMod"
GLOW = RAIZ + "/Content/Effects/Procedural/SoftGlow.png"

S = 0.22                 # DestelloAethon.ESCALA
BLANCO = (255.0, 252.0, 240.0)
ORO = (255.0, 240.0, 190.0)
VIOLETA = (196.0, 150.0, 255.0)

img = Image.open(GLOW).convert("RGBA")
w, h = img.size
cx, cy = (w - 1) / 2.0, (h - 1) / 2.0
alfa = img.getchannel("A")


def g(x):
    """Alfa del glow a radio normalizado x (0 = centro, 1 = borde del quad)."""
    if x >= 1.0:
        return 0.0
    return alfa.getpixel((int(round(cx)), int(round(cy - x * cy)))) / 255.0


def quads(latido, pulso_h):
    """La pila de quads redondos (lado, color, alpha) de Dibujar al latido dado."""
    halo = 295.0 * latido * S
    nucleo = 130.0 * latido * S
    return [
        (540.0 * 1.5 * S, VIOLETA, 0.055),
        (540.0 * 0.8 * S, VIOLETA, 0.10),
        (halo * 2.85, (255.0, 240.0, 190.0), 0.32 * pulso_h),
        (halo * 1.5, (255.0, 248.0, 225.0), 0.42 * pulso_h),
        (halo * 0.8, (255.0, 252.0, 240.0), 0.50 * pulso_h),
        (nucleo * 2.85, BLANCO, 1.0),
        (nucleo * 1.5, BLANCO, 1.0),
        (nucleo * 0.8, BLANCO, 1.0),
        (nucleo * 0.42 * 1.5, ORO, 0.65),
        (nucleo * 0.42 * 0.8, ORO, 0.65),
    ]


def luz(pila, r):
    rgb = [0.0, 0.0, 0.0]
    for lado, col, a in pila:
        gi = g(2.0 * r / lado)
        if gi <= 0.0:
            continue
        for k in range(3):
            rgb[k] += col[k] * a * gi
    return rgb


print("SoftGlow %dx%d · alfa a 25/50/75 %% del radio: %.3f / %.3f / %.3f"
      % (w, h, g(0.25), g(0.5), g(0.75)))
for nombre, latido, pulso in (("latido mínimo", 0.68, 0.64), ("latido medio", 1.0, 0.91), ("latido máximo", 1.0, 1.0)):
    pila = quads(latido, pulso)
    r = 0.0
    sat = None      # los 3 canales ≥ 255: blanco pleno
    veinte = None   # luz máxima de canal < 20 %
    diez = None     # < 10 %
    cinco = None    # < 5 %
    while r < 110.0:
        rgb = luz(pila, r)
        m = max(rgb)
        if sat is None and min(rgb) >= 255.0:
            sat = r
        if veinte is None and m < 51.0:
            veinte = r
        if diez is None and m < 25.5:
            diez = r
        if cinco is None and m < 12.75:
            cinco = r
        r += 0.25
    print("%-14s (núcleo %.1f px, halo %.1f px): blanco pleno hasta r = %s · <20 %% desde r = %s · <10 %% desde r = %s · <5 %% desde r = %s"
          % (nombre, 130.0 * latido * S, 295.0 * latido * S,
             "%.1f" % sat if sat is not None else "—", "%.1f" % veinte if veinte else "—",
             "%.1f" % diez if diez else "—", "%.1f" % cinco if cinco else "—"))

# Perlas y rayos (tamaño, no luz apilada): hasta dónde llegan
print("Perlas: corona 0 rx %.1f ry %.1f · corona 1 rx %.1f ry %.1f (px) · rayos: largo %.1f px a cada lado"
      % (218.0 * S, 134.0 * S, 300.0 * S, 90.0 * S, (255.0 + 165.0 * 0.55) * S))
print("Velo: 540·ESCALA = %.1f px" % (540.0 * S))

# ── La geometría del sistema de anillos (tier 2) para varios R ──
print()
print("Geometría de los DOS primeros aros de SigiloLib.SistemaAnillos (tier 2):")
print("   a(k) = R·(1.62 + 0.44·k) · b = a·(0.34 + 0.07·(k mod 3)) · "
      "tilt = −0.55 + 0.20·k · spin = ±(0.26 + 0.045·k) rad/s · glifos 6 + 2·k")


def paso_corto(a, b, th):
    """Distancia MÍNIMA del centro a la elipse girada (su paso más corto)."""
    # el punto de la elipse más cercano al centro: mínimos de |P(t)|²
    mejor = 1e9
    for n in range(4000):
        t = 2 * math.pi * n / 4000
        x, y = a * math.cos(t), b * math.sin(t)
        X = x * math.cos(th) - y * math.sin(th)
        Y = x * math.sin(th) + y * math.cos(th)
        d2 = X * X + Y * Y
        if d2 < mejor:
            mejor = d2
    return math.sqrt(mejor)


for R in (19.32, 42.0, 0.46 * 95.0, 0.46 * 540.0 * S, 0.46 * 152.0):
    a0, b0 = R * 1.62, R * 1.62 * 0.34
    a1, b1 = R * 2.06, R * 2.06 * 0.41
    esc = max(R / 52.0, 0.25) * 1.45
    print("   R = %6.2f px (0.46×%5.1f de cuerpo): aro0 a %6.1f b %5.1f paso ≥%5.1f · aro1 a %6.1f b %5.1f paso ≥%5.1f · glifo %.2f (trazo %.1f px, alto %.1f)"
          % (R, R / 0.46, a0, b0, paso_corto(a0, b0, -0.55), a1, b1, paso_corto(a1, b1, -0.35),
             esc, 3.3 * esc, 14.0 * esc))
