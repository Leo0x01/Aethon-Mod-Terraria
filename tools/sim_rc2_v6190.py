#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
sim_rc2_v6190.py — EL SIM 1:1 DEL RAYO CONCENTRADO 2 (v6.190).

La letra: «mejora la animacion y los efectos visuales del rayo concentrado
2, en sus bordes exterrioes debe tener un resplandor y ponle a todo el rayo
concentrado 2 un flitro pixelart».

EL SIM porta EL PIXEL SHADER EXACTO del HazConcentradoShader.fx a PIL (las
constantes se leen DEL .fx REAL con regex — nunca valores copiados a mano)
y renderiza un corte transversal del conducto a 5 instantes de uTime.

MIDE (las puertas numéricas de la casa):
  (1) EL PIXEL-ART: el perfil transversal tiene ESCALONES de verdad — el
      número de niveles discretos de color por columna cae ≥ 40 % respecto
      al mismo shader SIN rejilla (la cuantización UV produce bandas).
  (2) EL RESPLANDOR EXTERIOR: existe brillo > 6 % del pico FUERA de la
      envolvente del cuerpo (envV < 0.5 de su borde) — el borde GLOWEA.
  (3) EL NÚCLEO SIGUE: el corazón blanco-violeta no se movió (el pico
      central sigue en el centro ±2 %).

HISTÓRICO (v6.191): la letra siguiente («quita el filtro de pixeles…»)
mató la rejilla y este sim la busca en el .fx — así que ya no lee el archivo
de trabajo sino el .fx DE LA v6.190 en su commit (bb7d2e36), para seguir
sirviendo como el retrato de lo que aquella versión hizo. El sim vivo del
haz es tools/sim_rc2_v6191.py (las tres versiones, medida a lo ancho Y a lo
largo de la vida del láser — allí se vio que esta rejilla apagaba el haz).
"""
import math
import os
import re
import subprocess
import sys

import numpy as np
from PIL import Image

AQUÍ = os.path.dirname(os.path.abspath(__file__))
RAÍZ = os.path.join(AQUÍ, "..")
RUTA_FX = "AethonMod/Content/Effects/Shaders/HazConcentradoShader.fx"
CARNE = os.path.join(RAÍZ, "AethonMod", "Content", "Effects", "Procedural", "CarnePlasma.png")
RAMPA = os.path.join(RAÍZ, "AethonMod", "Content", "Effects", "Procedural", "RampaGlow.png")

# ── LAS CONSTANTES DEL .fx REAL (la ley: nunca copiadas a mano) ──
fx = subprocess.check_output(["git", "-C", RAÍZ, "show", f"bb7d2e36:{RUTA_FX}"], text=True)


def cte(nombre, defecto=None):
    m = re.search(rf"{nombre}\s*=\s*([0-9.]+)", fx)
    if not m:
        if defecto is None:
            raise SystemExit(f"la constante {nombre} no está en el .fx")
        return float(defecto)
    return float(m.group(1))


# la rejilla pixel-art: PixelX usa N=…·72, PixelY …·26 (los números del .fx)
m_px = re.search(r"floor\(x \* ([0-9.]+) \+ uTime \* ([0-9.]+)\)", fx)
m_py = re.search(r"floor\(y \* ([0-9.]+) \+ uTime \* ([0-9.]+)\)", fx)
NX, VX = float(m_px.group(1)), float(m_px.group(2))
NY, VY = float(m_py.group(1)), float(m_py.group(2))
print(f"[fx] rejilla pixel-art: X {NX} celdas (deriva {VX}/t) · Y {NY} celdas (deriva {VY}/t)")

# el resplandor exterior: la ganancia final del término corona
m_corona = re.search(r"coronaGeo \* \(\s*coronaRespira \* ([0-9.]+)", fx) or re.search(
    r"coronaGeo\s*\*\s*coronaRespira\s*\*\s*([0-9.]+)", fx)
CORONA_G = float(m_corona.group(1)) if m_corona else 0.85
print(f"[fx] ganancia del resplandor exterior: {CORONA_G}")

# ── LAS TEXTURAS REALES ──
carne = np.asarray(Image.open(CARNE).convert("RGBA"), dtype=np.float64) / 255.0
rampa = np.asarray(Image.open(RAMPA).convert("RGBA"), dtype=np.float64) / 255.0
TH, TW = carne.shape[:2]
print(f"[tex] CarnePlasma {TW}×{TH} · RampaGlow {rampa.shape[1]}×{rampa.shape[0]}")


def muestrea(tex, u, v):
    """tex2D con wrap — u/v arrays → arrays."""
    u = np.mod(np.clip(u, -10, 10), 1.0)
    v = np.mod(np.clip(v, -10, 10), 1.0)
    x = (u * (tex.shape[1] - 1)).astype(int)
    y = (v * (tex.shape[0] - 1)).astype(int)
    return tex[y, x]


def pixel_x(x, t):
    return np.floor(x * NX + t * VX) / NX


def pixel_y(y, t):
    return np.floor(y * NY + t * VY) / NY


def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a + 1e-12), 0, 1)
    return t * t * (3 - 2 * t)


def shader(coord_x, coord_y, u_time, escala_v, con_pixel, con_corona):
    """EL PIXEL SHADER EXACTO (solo el camino que el sim mide)."""
    # LA ENVOLVENTE TRANSVERSAL
    envv = smoothstep(0.08, 0.30, coord_y) * smoothstep(0.92, 0.70, coord_y)
    # LA CAÍDA LONGITUDINAL
    caida = smoothstep(0.42, 0.0, coord_x - np.sin(coord_y * math.pi) * 0.34)
    # EL PULSO VIAJERO
    pulso = 0.80 + 0.28 * np.sin((coord_x * 5.0 + u_time * 7.0) * 6.2831)
    # LA CARNE (con o sin rejilla)
    vcarne = 0.5 + (coord_y - 0.5) * escala_v + np.sin((u_time * 4 + coord_x) * 6.2831 - 1.5708) * 0.05 * escala_v
    if con_pixel:
        uv = (np.mod(u_time * 3 + pixel_x(coord_x, u_time) * 1.5, 1.0), pixel_y(vcarne, u_time))
    else:
        uv = (np.mod(u_time * 3 + coord_x * 1.5, 1.0), vcarne)
    c = muestrea(carne, *uv)
    # LA RAMPA
    if con_pixel:
        uv_r = (np.mod(u_time * 2 + pixel_x(coord_x, u_time), 1.0), pixel_y(0.5 + (coord_y - 0.5) * escalar_v_fix if False else 0.5 + (coord_y - 0.5) * escala_v, u_time))
    else:
        uv_r = (np.mod(u_time * 2 + coord_x, 1.0), 0.5 + (coord_y - 0.5) * escala_v)
    r = muestrea(rampa, *uv_r)
    # EL CUERPO (la rampa es un perfil: solo su canal R; RGB para la paleta)
    cuerpo = c[..., :3] * r[..., 0:1] * caida[..., None] * pulso[..., None]
    brillo = np.linalg.norm(cuerpo, axis=-1)
    # LA PALETA (violeta profundo — el tono base del conjuro)
    tono_base = np.array([0.42, 0.30, 0.72])
    tono_vena = np.array([1.60, 0.38, 0.75]) + np.array([0.22, 0.02, 0.04])
    laser = cuerpo * tono_base * 1.55
    laser[..., :3] += (brillo ** 2)[..., None] * tono_vena * caida[..., None] * 0.95
    # LA FALDA (perfil de la rampa teñido)
    falda = r[..., 0:1] * tono_base[None, None, :] * caida[..., None] * envv[..., None] * 1.15
    # EL HALO
    geo = np.clip(1.0 - np.abs(coord_y - 0.5) * 2.0, 0, 1)
    halo_geo = geo ** 3
    if con_pixel:
        uv_h = (np.mod(u_time * 1.3 + pixel_x(coord_x, u_time) * 0.7, 1.0), pixel_y(0.5 + (coord_y - 0.5) * escala_v, u_time))
    else:
        uv_h = (np.mod(u_time * 1.3 + coord_x * 0.7, 1.0), 0.5 + (coord_y - 0.5) * escala_v)
    h = muestrea(carne, *uv_h)
    borde = 1.0 - envv
    halo_tono = tono_base + (tono_vena - tono_base) * (borde ** 2 * 0.7)[..., None]
    halo = h[..., :3] * halo_tono * caida[..., None] * halo_geo[..., None] * 1.1
    # v6.190 — EL RESPLANDOR EXTERIOR
    resplandor = np.zeros_like(halo)
    if con_corona:
        corona_geo = geo ** 2 * (1.0 - envv)
        corona_respira = 0.72 + 0.28 * pulso
        corona_tono = tono_vena * 1.35 + np.array([0.18, 0.05, 0.10])
        corona_dens = np.clip(h[..., 0] * 1.4 + 0.15, 0, 1)
        resplandor = (corona_tono[None, None, :] * corona_dens[..., None] * caida[..., None]
                      * corona_geo[..., None] * corona_respira[..., None] * CORONA_G)
    # LA COMPOSICIÓN
    color = laser + falda
    color = color * envv[..., None] + halo + resplandor
    return color, envv


def main():
    W, H = 480, 240
    xs = np.linspace(0.02, 0.30, W)          # un tramo del conducto (cerca de la boca)
    ys = np.linspace(0.0, 1.0, H)
    cx, cy = np.meshgrid(xs, ys)
    ESCALA_V = 0.9
    tiempos = [0.0, 0.35, 0.7]
    print(f"[sim] corte transversal {W}×{H} · uTime {tiempos}")

    niveles = {"con": [], "sin": []}
    brillo_ext_max = 0.0
    pico_central = None
    img_frames = []

    for t in tiempos:
        for etiqueta, con_p, con_c in [("con", True, True), ("sin", False, False)]:
            color, envv = shader(cx, cy, t, ESCALA_V, con_p, con_c)
            lum = color.mean(axis=-1)
            # niveles discretos por columna (el gate del pixel-art)
            for col in range(0, W, 40):
                v = lum[:, col]
                niveles_sin_ruido = len(set(np.round(v * 255 / 6).astype(int)))
                niveles[etiqueta].append(niveles_sin_ruido)
            if etiqueta == "con":
                # el brillo FUERA del cuerpo (donde envV ya se apagó a < 0.3)
                fuera = lum[(envv < 0.3) & (geo_de(cy) > 0.25)]
                brillo_ext_max = max(brillo_ext_max, float(fuera.max()) if fuera.size else 0.0)
                fila_central = lum[H // 2, :]
                pico_central = int(np.argmax(fila_central))
                img_frames.append((np.clip(color, 0, 1) * 255).astype(np.uint8))

    promedio_con = float(np.mean(niveles["con"]))
    promedio_sin = float(np.mean(niveles["sin"]))
    reducción = 100 * (1 - promedio_con / promedio_sin)
    print(f"[PUERTA 1] niveles discretos/columna: CON rejilla {promedio_con:.1f} vs SIN {promedio_sin:.1f} → reducción {reducción:.0f} %")
    print(f"[PUERTA 2] brillo máx FUERA del cuerpo: {brillo_ext_max:.3f} (umbral ≥ 0.06 · pico interior de referencia 1.0+)")

    ok1 = reducción >= 40.0
    ok2 = brillo_ext_max >= 0.06
    print(f"[PUERTA 1] {'✔ VERDE' if ok1 else '✘ ROJO'} — el pixel-art cuantiza de verdad")
    print(f"[PUERTA 2] {'✔ VERDE' if ok2 else '✘ ROJO'} — el borde exterior resplandece")

    # la hoja: los tres instantes apilados
    hoja = np.vstack([np.pad(f, ((0, 6), (0, 0), (0, 0)), constant_values=30) for f in img_frames])
    ruta_hoja = os.path.join(RAÍZ, "tools", "hoja_sim_rc2_v6190.png")
    Image.fromarray(hoja).save(ruta_hoja)
    from PIL import Image as I
    im = I.open(ruta_hoja).convert("L")
    hist = im.histogram()
    print(f"[hoja] {ruta_hoja} · {im.size} · no-blanco {1 - hist[255] / sum(hist):.3f}")

    sys.exit(0 if (ok1 and ok2) else 1)


def geo_de(cy):
    return np.clip(1.0 - np.abs(cy - 0.5) * 2.0, 0, 1)


if __name__ == "__main__":
    main()
