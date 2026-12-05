#!/usr/bin/env python3
# hornea_abecedario.py — EL ABECEDARIO DE RUNAS de la familia del sello (v6.203).
#
# Por qué: las runas de la casa se pintan con SoftGlow ESTIRADO por trazo (una
# elipse radial con el centro caliente): a 11×15 px (los anillos) se leen como
# runas; a 27 px (una letra que vuela) cada trazo queda en un rombo desvanecido
# y la letra se ve «borrosa», y los trazos paralelos de los tintes pálidos
# SUMAN (lote aditivo) y se funden en una mancha blanca.
#
# Qué: hornea los 36 glifos de los cuatro alfabetos de la casa (RunasVacio 8,
# RunasAbismo 12, RunasSolares 8, RunasCorona 8 — las MISMAS coordenadas que
# OrbitaLib/SigiloLib, leídas de su fuente) en UNA lámina blanca con dos
# máscaras por glifo: el CUERPO (trazo grueso, con el halo tenue horneado) y el
# FILO (trazo fino, más vivo arriba). En el juego cada runa son dos quads
# teñidos (cuerpo + punta): los trazos ya se solapan DENTRO de la máscara, así
# que una runa jamás satura, cuesta 2 quads en vez de 9 y se lee como letra.
#
# Uso: python3 -I hornea_abecedario.py   (escribe la lámina en el mod y una
#       vista previa ampliada en vision_v6203/)
import os
import re
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

RAIZ = "/home/z/my-project/mod/AethonMod/Content"
SALIDA = os.path.join(RAIZ, "Effects/Procedural/AbecedarioRunas.png")
VISTA = "/home/z/my-project/vision_v6203/abecedario_previa.png"

CELDA_ANCHO, CELDA_ALTO = 40, 48      # texels por glifo (con el margen del halo)
COLUMNAS, FILAS = 12, 6               # 36 glifos · 2 máscaras (cuerpo | filo)
ALTO_GLIFO = 32.0                     # texels que mide el glifo (14 unidades: y de −7 a 7)
S = ALTO_GLIFO / 14.0                 # texels por unidad local
SS = 6                                # submuestras por texel (antialias)
R_CUERPO, R_FILO = 1.5, 0.85          # radios de trazo en texels (FWHM 3 · 1.7)
SIGMA_CUERPO, SIGMA_FILO = 0.55, 0.35
SIGMA_HALO, PESO_HALO = 3.0, 0.28

BIBLIOTECAS = [
    ("VFX/OrbitaLib.cs", "RunasVacio"),
    ("VFX/OrbitaLib.cs", "RunasAbismo"),
    ("VFX/SigiloLib.cs", "RunasSolares"),
    ("VFX/SigiloLib.cs", "RunasCorona"),
]

PUNTO = re.compile(r"new(?:\s+Vector2)?\(\s*(-?\d+(?:\.\d+)?)f?\s*,\s*(-?\d+(?:\.\d+)?)f?\s*\)")


def leer_glifos():
    """Los glifos de las cuatro bibliotecas, en su orden (el del índice de la lámina)."""
    glifos = []
    for rel, nombre in BIBLIOTECAS:
        texto = open(os.path.join(RAIZ, rel), encoding="utf-8").read()
        m = re.search(re.escape(nombre) + r"\s*=\s*new Vector2\[\]\[\]\s*\{(.*?)\n\s*\};", texto, re.S)
        if not m:
            raise SystemExit("no encontré " + nombre + " en " + rel)
        cuerpo = m.group(1)
        for g in re.finditer(r"new Vector2\[\]\s*\{(.*?)\}", cuerpo, re.S):
            pts = [(float(a), float(b)) for a, b in PUNTO.findall(g.group(1))]
            if len(pts) < 2 or len(pts) % 2:
                raise SystemExit("%s: glifo con %d puntos (deben ser pares): %s" % (nombre, len(pts), pts))
            glifos.append((nombre, pts))
        print("%-14s %2d glifos" % (nombre, len(re.findall(r"new Vector2\[\]\s*\{", cuerpo))))
    return glifos


def distancia_minima(pxs, pys, pts):
    """Distancia de cada punto de muestreo al trazo más cercano (pares consecutivos)."""
    mejor = np.full(pxs.shape, 1e9, dtype=np.float64)
    for k in range(0, len(pts), 2):
        (ax, ay), (bx, by) = pts[k], pts[k + 1]
        ax, ay = 20.0 + ax * S, 24.0 + ay * S
        bx, by = 20.0 + bx * S, 24.0 + by * S
        dx, dy = bx - ax, by - ay
        largo2 = dx * dx + dy * dy
        if largo2 < 1e-9:
            t = np.zeros_like(pxs)
        else:
            t = np.clip(((pxs - ax) * dx + (pys - ay) * dy) / largo2, 0.0, 1.0)
        d2 = (pxs - (ax + t * dx)) ** 2 + (pys - (ay + t * dy)) ** 2
        mejor = np.minimum(mejor, d2)
    return np.sqrt(mejor)


def cobertura(pts, radio):
    """Cobertura antialiased (0..1) de los trazos con radio `radio`, en texels."""
    desv = (np.arange(SS) + 0.5) / SS
    pxs = (np.arange(CELDA_ANCHO)[None, :, None] + desv[None, None, :]).reshape(-1)
    pys = (np.arange(CELDA_ALTO)[None, :, None] + desv[None, None, :]).reshape(-1)
    X, Y = np.meshgrid(pxs, pys)
    dentro = distancia_minima(X, Y, pts) <= radio
    return dentro.reshape(CELDA_ALTO, SS, CELDA_ANCHO, SS).mean(axis=(1, 3))


def main():
    glifos = leer_glifos()
    if len(glifos) != COLUMNAS * FILAS // 2:
        raise SystemExit("esperaba 36 glifos y leí %d" % len(glifos))
    xs = [p[0] for _, pts in glifos for p in pts]
    ys = [p[1] for _, pts in glifos for p in pts]
    print("coordenadas locales: x %.2f..%.2f · y %.2f..%.2f (la celda admite x ±%.2f · y ±%.2f)" % (
        min(xs), max(xs), min(ys), max(ys), (CELDA_ANCHO / 2) / S, (CELDA_ALTO / 2) / S))
    if abs(min(xs)) > (CELDA_ANCHO / 2 - 3) / S or abs(max(xs)) > (CELDA_ANCHO / 2 - 3) / S:
        raise SystemExit("un glifo se sale de la celda en X")

    hoja = np.zeros((FILAS * CELDA_ALTO, COLUMNAS * CELDA_ANCHO), dtype=np.float64)
    filas_gradiente = np.clip((np.arange(CELDA_ALTO) - (24.0 - 7.0 * S)) / ALTO_GLIFO, 0.0, 1.0)
    gradiente = 1.0 - 0.45 * filas_gradiente                       # el filo vive arriba
    informe = []
    for i, (nombre, pts) in enumerate(glifos):
        col, fila = i % 6, i // 6
        base = cobertura(pts, R_CUERPO)
        cuerpo = ndimage.gaussian_filter(base, SIGMA_CUERPO)
        halo = ndimage.gaussian_filter(base, SIGMA_HALO) * PESO_HALO
        cuerpo = 1.0 - (1.0 - np.clip(cuerpo, 0, 1)) * (1.0 - halo)
        filo = ndimage.gaussian_filter(cobertura(pts, R_FILO), SIGMA_FILO) * gradiente[:, None]
        y0, x0 = fila * CELDA_ALTO, col * CELDA_ANCHO
        hoja[y0:y0 + CELDA_ALTO, x0:x0 + CELDA_ANCHO] = np.clip(cuerpo, 0, 1)
        hoja[y0:y0 + CELDA_ALTO, x0 + 6 * CELDA_ANCHO:x0 + 7 * CELDA_ANCHO] = np.clip(filo, 0, 1)
        # la medición: FWHM del trazo vertical central (o del trazo más vertical)
        informe.append((i, nombre, float(cuerpo.max()), float(filo.max()), len(pts) // 2))

    alfa = np.round(hoja * 255).astype(np.uint8)
    rgb = np.full(alfa.shape + (3,), 255, dtype=np.uint8)
    # como ImageIO.ToRaw de tML: el texel transparente vale cero (sin halos de borde)
    rgb[alfa == 0] = 0
    Image.fromarray(np.dstack([rgb, alfa]), "RGBA").save(SALIDA, optimize=True)
    print("lámina:", SALIDA, Image.open(SALIDA).size, "%d bytes" % os.path.getsize(SALIDA))

    # ── LA VISTA PREVIA (lo que verá el juego, teñida de oro, a 1× y a 4×) ──
    tex = np.asarray(Image.open(SALIDA).convert("RGBA")).astype(np.float64) / 255.0
    cuerpo_t, filo_t = tex[:, :6 * CELDA_ANCHO], tex[:, 6 * CELDA_ANCHO:]
    a_c, a_f = cuerpo_t[..., 3], filo_t[..., 3]
    vista = np.zeros(cuerpo_t.shape[:2] + (3,))
    vista += a_c[..., None] * (np.array([255, 180, 70]) / 255.0) * 0.45     # RunaDorada
    vista += a_f[..., None] * (np.array([255, 235, 175]) / 255.0) * 0.55    # RunaDoradaTip
    vista += np.array([0.035, 0.02, 0.055])                                   # el fondo de la arena de noche
    vista8 = np.clip(vista * 255, 0, 255).astype(np.uint8)
    una = Image.fromarray(vista8, "RGB")
    grande = una.resize((una.width * 4, una.height * 4), Image.BILINEAR)
    hoja_v = Image.new("RGB", (grande.width, una.height + grande.height + 8), (10, 6, 14))
    hoja_v.paste(una, (0, 0))
    hoja_v.paste(grande, (0, una.height + 8))
    os.makedirs(os.path.dirname(VISTA), exist_ok=True)
    hoja_v.save(VISTA)
    print("vista previa:", VISTA, hoja_v.size)

    # ── LA MEDICIÓN NUMÉRICA ──
    print("glifo · biblioteca · alfa máx del cuerpo / del filo · trazos")
    for i, nombre, mc, mf, trazos in informe:
        print("  %2d · %-13s · %.2f / %.2f · %d" % (i, nombre, mc, mf, trazos))
    # FWHM del trazo vertical del glifo 0 (S0: (0,−7)→(0,7)) en la fila central
    fila_central = hoja[24, :CELDA_ANCHO]
    mitad = fila_central[fila_central >= 0.5 * fila_central.max()]
    print("FWHM del trazo vertical del glifo 0 en la celda de cuerpo: %.2f texels (columnas %s)" % (
        len(mitad), np.where(fila_central >= 0.5 * fila_central.max())[0].tolist()))
    print("halo máximo fuera del trazo: %.3f" % float(np.sort(hoja[:CELDA_ALTO, :CELDA_ANCHO].ravel())[-40]))


if __name__ == "__main__":
    sys.exit(main())
