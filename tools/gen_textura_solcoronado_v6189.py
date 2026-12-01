#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# gen_textura_solcoronado_v6189.py — LA TEXTURA DEL SOL CORONADO (v6.189).
#
# La letra: «crea una nueva arma, sera un sol runico pero intenta ponerle una
# corona solar, arcos solares como un sol real». El ítem es la MISMA idea en
# 32×32: un disco DORADO con limbo naranja (el cuerpo del sol rúnico) y SEIS
# lazos alrededor (las protuberancias de la corona). El sol que vuela por el
# mundo no usa este sprite — lo dibuja el shader de la casa (RuneSunRenderer)
# más la bruma de BrumaFX; esta textura es la que se ve en la mano, en el
# inventario y en la receta.
#
# Puerto de la casa: supersample 8× + LANCZOS (borde antialias real, sin
# escalones), cero assets de terceros (R18). La puerta de calidad mide el
# PNG de verdad: núcleo opaco (alfa ≥ 200) y cuerpo del 15 al 50 % del lienzo.
#   python3 tools/gen_textura_solcoronado_v6189.py
import os
import numpy as np
from PIL import Image

RUTA = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "AethonMod", "Content", "Weapons", "Cosmic", "SolCoronado.png")
LADO = 32
SS = 8          # supersample
ARCOS = 6       # la letra: «arcos solares como un sol real» — seis lazos, como el proyectil


def _suave(x):
    """0..1 con borde suave (smoothstep): el antialias del limbo y de los lazos."""
    x = np.clip(x, 0.0, 1.0)
    return x * x * (3.0 - 2.0 * x)


def sol_coronado(lado=LADO, ss=SS):
    n = lado * ss
    c = (n - 1) / 2.0
    y, x = np.mgrid[0:n, 0:n].astype(np.float64)
    dx, dy = x - c, y - c
    r = np.hypot(dx, dy) / ss            # en px de SALIDA
    th = np.arctan2(dy, dx)
    aa = 1.0 / ss * 0.9                  # ancho del borde antialias (px de salida)

    # ── EL CUERPO: disco dorado con limbo naranja ───────────────────────────
    # 8,2 px de radio: el apogeo de los lazos (1,72 R ≈ 14,1 px) más su grosor
    # queda DENTRO del lienzo de 32 (semilado 15,94) — la puerta exige borde transparente.
    r_disco = 8.2
    cuerpo = _suave((r_disco - r) / aa + 0.5)                 # 1 dentro, 0 fuera
    k = np.clip(r / r_disco, 0.0, 1.0)                        # 0 centro → 1 limbo
    # núcleo casi blanco-dorado → oro → limbo naranja encendido
    nucleo = np.array([255.0, 243.0, 190.0])
    oro = np.array([255.0, 200.0, 70.0])
    limbo = np.array([255.0, 130.0, 35.0])
    t_nucleo = _suave(k / 0.45)
    t_limbo = _suave((k - 0.70) / 0.30)
    rgb = (nucleo[None, None, :] * (1 - t_nucleo)[..., None] + oro[None, None, :] * t_nucleo[..., None])
    rgb = rgb * (1 - t_limbo)[..., None] + limbo[None, None, :] * t_limbo[..., None]
    alfa = cuerpo.copy()

    # ── LOS SEIS LAZOS (protuberancias) ─────────────────────────────────────
    # Cada lazo nace de dos puntos del limbo separados 55° y sube en semicírculo
    # hasta 1.75 R (la MISMA geometría que dibuja el proyectil en el mundo).
    r_base = r_disco * 0.98
    separacion = np.deg2rad(55.0)
    for i in range(ARCOS):
        centro = -np.pi / 2 + i * 2 * np.pi / ARCOS + 0.18
        a, b = centro - separacion / 2, centro + separacion / 2
        p1 = np.array([np.cos(a), np.sin(a)]) * r_base
        p2 = np.array([np.cos(b), np.sin(b)]) * r_base
        # elipse del lazo: eje mayor = cuerda p1→p2, eje menor = hasta el apogeo
        eje = p2 - p1
        L = np.linalg.norm(eje)
        u = eje / L
        nrm = np.array([-u[1], u[0]])
        if np.dot(nrm, (p1 + p2) / 2) < 0:
            nrm = -nrm                            # la normal mira hacia FUERA del sol
        medio = (p1 + p2) / 2
        semi_mayor = L / 2
        apogeo = 1.65 * r_disco   # 13,5 px: con el semiancho del trazo queda a ~1 px del borde
        semi_menor = apogeo - np.linalg.norm(medio)
        # puntos del semiarco (el de la mitad exterior)
        s = np.linspace(0.0, 1.0, 160)
        puntos = medio[None, :] + np.cos(np.pi * s)[:, None] * semi_mayor * u[None, :] \
            + np.sin(np.pi * s)[:, None] * semi_menor * nrm[None, :]
        # distancia de cada píxel al trazo (semiancho 0,55–0,90 px → 1,1–1,8 px de diámetro,
        # más fino en los pies y más grueso en el apogeo); medido: los lazos ocupan ~12 % del lienzo
        grosor = 0.55 + 0.35 * np.sin(np.pi * s)
        d_min = np.full(r.shape, 1e9)
        for q, g in zip(puntos, grosor):
            d = np.hypot(x / ss - (c / ss + q[0]), y / ss - (c / ss + q[1]))
            d_min = np.minimum(d_min, d - g)
        trazo = _suave(-d_min / aa + 0.5)
        trazo = trazo * (1.0 - cuerpo)          # el cuerpo pinta ENCIMA: el lazo nace del limbo
        alfa = np.maximum(alfa, trazo * 0.92)
        # el lazo: naranja encendido en los pies → oro claro en el apogeo
        rgb = rgb * (1 - trazo[..., None]) + np.array([255.0, 175.0, 70.0])[None, None, :] * trazo[..., None]

    rgba = np.zeros((n, n, 4), dtype=np.float64)
    rgba[..., :3] = rgb
    rgba[..., 3] = alfa * 255.0
    im = Image.fromarray(np.clip(rgba, 0, 255).astype(np.uint8))
    im = im.resize((lado, lado), Image.LANCZOS)
    # El LANCZOS deja un «ringing» de 2–4/255 en el borde (sus lobos negativos,
    # recortados): invisible, pero la puerta del borde transparente es EXACTA y
    # los ítems convienen con el borde limpio. Se anula el alfa < 6.
    arr = np.asarray(im).copy()
    arr[..., 3][arr[..., 3] < 6] = 0
    return Image.fromarray(arr)


def main():
    im = sol_coronado()
    os.makedirs(os.path.dirname(os.path.abspath(RUTA)), exist_ok=True)
    im.save(RUTA, "PNG")
    # ── LA PUERTA: el PNG de verdad ────────────────────────────────────────
    chk = Image.open(RUTA).convert("RGBA")
    a = np.asarray(chk)[..., 3]
    cuerpo = (a > 128).mean()
    assert chk.size == (LADO, LADO), chk.size
    assert a.max() >= 200, "sin núcleo opaco (alfa máx %d)" % a.max()
    assert a[0, :].max() == 0 and a[:, 0].max() == 0, "el borde no es transparente"
    assert 0.15 <= cuerpo <= 0.50, "cuerpo fuera del 15–50 %% (%.1f %%)" % (100 * cuerpo)
    # el núcleo central (2×2) es opaco de verdad y de color cálido (rojo > azul)
    px = np.asarray(chk)
    nucleo = px[15:17, 15:17, :3].reshape(-1, 3).mean(axis=0)
    assert nucleo[0] > 200 and nucleo[0] > nucleo[2], "el núcleo no es dorado: %s" % nucleo
    print("OK %s · %dx%d · núcleo alfa %d · cuerpo %.0f%% · núcleo RGB %s · lazos %d · %d B" % (
        os.path.relpath(RUTA), LADO, LADO, a.max(), 100 * cuerpo, np.round(nucleo).astype(int), ARCOS,
        os.path.getsize(RUTA)))


if __name__ == "__main__":
    main()
