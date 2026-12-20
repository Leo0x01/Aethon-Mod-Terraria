#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""calc_bruma_v6238.py — LA CUENTA GEOMÉTRICA de la bruma congelada (v6.238).

La carta: «como mejora de rendimiento toda la bruma de fondo en el mundo
interior tiene que dejar de moverse, en el momento de un combate toda la bruma
del fondo del paisaje del mundo interior debe congelarse, esto para mejorar el
rendimiento».

Este sandbox NO tiene tarjeta gráfica (el servidor del arnés no dibuja): lo que
sí se puede contar son los PÍXELES MEZCLADOS por fotograma que pide cada capa,
que es lo que la tarjeta tiene que procesar, antes y después de las postales.
La cuenta sale de las fórmulas DE VERDAD del código:

  · EL PAISAJE (CieloInteriorEterno.PintarLasBandas): dos MistBand sobre un
    área de (w+520)×(h+320); cada MistBand son 6 bocanillas de radio
    size/2 con size = alto del área × (0,9 capa 0 · 1,25 capa 1).
  · EL VELO (SubmundoGrimorio.DibujarLaBrumaDelVelo): cuatro bocanillas
    (radios 0,60·h · 0,54·h · 0,26·w · 0,28·w) y tres racimos Cloud
    (radios 0,44·h × 5 bocanillas · 0,40·h × 4 · 0,30·h × 3; cada bocanilla
    de racimo mide de media 0,57·radio del racimo).
  · UNA BOCANILLA (EfectoDeBruma.PuffBody): 1 núcleo de (2r)² px + el smear
    (copias del núcleo cayendo por la velocidad) + n sub-blobs del borde con
    n = min(14, round(0,45·r·calidad)) y radio medio 0,40·r cada uno.
  · DESPUÉS (las postales): UN blit por capa del tamaño de la postal
    (pantalla × EscalaDeLaPostal; 1080p al 100 %, 2K al 79 %, 4K al 53 %).

El viento del mundo típico se toma a 0,4 (suave): solo mueve el smear de las
bandas del cielo, no el del velo (las bocanillas del velo no llevan
velocidad). Nada de esto es una MEDICIÓN: es la cuenta geométrica.
"""
import math

# ── lo que se dibuja ──────────────────────────────────────────────────────
CALIDADES_BANDA = 0.35          # MistBand(..., quality: 0.35)
VIENTO_DEL_MUNDO = 0.4           # el típico: solo afecta al smear
VIENTOS_DE_BANDA = (11.0, 19.0) # VientoDeLaBanda del paisaje


def bocanilla_px(radio, calidad, velocidad=0.0, viento_mundo=VIENTO_DEL_MUNDO):
    """Píxeles mezclados (media) de una bocanilla de radio dado."""
    if radio < 1.5:
        return 0.0, 0
    px, quads = 4.0 * radio * radio, 1          # el núcleo: (2r)²
    vlen = abs(velocidad)
    if vlen > 2.5:                               # EL SMEAR: copias cayendo atrás
        copias = min(6, max(1, int(vlen * 0.8)))
        for j in range(1, copias + 1):
            ss = 1.0 - j / (copias + 2.0)
            px += 4.0 * radio * radio * ss * ss
            quads += 1
    n = min(14, max(2, round(0.45 * radio * calidad)))
    px += n * 0.67 * radio * radio               # el borde: n blobs de (0,8·r)² de media
    quads += n
    return px, quads


def paisaje_px(w, h):
    """Las DOS bandas del cielo interior, en vivo (MistBand × 2)."""
    alto = h + 320.0
    total_px, total_q = 0.0, 0
    for capa, viento in enumerate(VIENTOS_DE_BANDA):
        size = alto * (0.9 + capa * 0.35)
        vlen = (viento + viento_mundo_para(capa)) * 0.25
        for k in range(6):
            px, q = bocanilla_px(size * 0.5, CALIDADES_BANDA, velocidad=vlen)
            total_px += px
            total_q += q
    return total_px, total_q


def viento_mundo_para(_capa):
    return VIENTO_DEL_MUNDO * 5.0                # windTotal = wind + viento·5


def velo_px(w, h):
    """La bruma del velo, en vivo (4 bocanillas + 3 racimos)."""
    total_px, total_q = 0.0, 0
    for radio, calidad in ((h * 0.60, 0.8), (h * 0.54, 0.8),
                           (w * 0.26, 0.6), (w * 0.28, 0.6)):
        px, q = bocanilla_px(radio, calidad)
        total_px += px
        total_q += q
    for radio, bocanillas in ((h * 0.44, 5), (h * 0.40, 4), (h * 0.30, 3)):
        r_bocanilla = radio * 0.57                # 0,42 + 0,30·media(h1) = 0,57
        for _ in range(bocanillas):
            px, q = bocanilla_px(r_bocanilla, 0.7)
            total_px += px
            total_q += q
    return total_px, total_q


def escala_de_la_postal(w, h):
    """EscalaDeLaPostal del mod: min(1, √(2 300 000 / (w·h)))."""
    if w <= 0 or h <= 0:
        return 1.0
    return min(1.0, math.sqrt(2300000.0 / (w * h)))


def humano(px):
    if px >= 1e9:
        return f"{px / 1e9:6.2f} Gpx"
    if px >= 1e6:
        return f"{px / 1e6:6.1f} Mpx"
    return f"{px / 1e3:6.1f} kpx"


print(__doc__.splitlines()[0])
print(f"viento del mundo típico: {VIENTO_DEL_MUNDO} · "
      "medición de GPU: NO (este sandbox no dibuja) — cuenta geométrica")
print()
print(f"{'pantalla':>12} {'postal':>6} | {'ANTES (en vivo)':>26} | {'DESPUÉS (2 blits)':>18} | "
      f"{'ahorro':>7} | {'pantallas que ya no se mezclan':>31}")
antes_total, despues_total = 0.0, 0.0
for w, h in ((1280, 720), (1920, 1080), (2560, 1440), (3840, 2160)):
    banda_px, banda_q = paisaje_px(w, h)
    velo_px_, velo_q = velo_px(w, h)
    antes = banda_px + velo_px_
    escala = escala_de_la_postal(w, h)
    postal = w * escala * h * escala             # un blit por postal
    despues = 2.0 * postal
    antes_total += antes
    despues_total += despues
    pantalla = w * h
    print(f"{w:>5}×{h:<6} {escala:6.3f} | {humano(antes):>11} {banda_q + velo_q:>4} quads | "
          f"{humano(despues):>11} 2 quads | {1 - despues / antes:6.1%} | "
          f"{antes / pantalla:5.1f} → {despues / pantalla:4.1f}")
assert despues_total < antes_total

print()
print("a una tarjeta modesta que mezcla 2 Gpx/s, cada fotograma de combate deja de")
print("procesar (indicativo, NO medido — solo el paisaje y el velo; las brumas del")
print("mundo y los tentáculos se siguen dibujando en vivo, quietas):")
for w, h in ((1280, 720), (1920, 1080), (2560, 1440), (3840, 2160)):
    banda_px, _ = paisaje_px(w, h)
    velo_px_, _ = velo_px(w, h)
    escala = escala_de_la_postal(w, h)
    ahorrado = banda_px + velo_px_ - 2.0 * w * escala * h * escala
    print(f"  {w}×{h}: {humano(ahorrado)} → {ahorrado / 2e9 * 1000:5.0f} ms a 2 Gpx/s · "
          f"{ahorrado / 4e9 * 1000:5.0f} ms a 4 Gpx/s")
print("el horneado de las postales cuesta UNA vez al congelarse (un dibujo en vivo más")
print("dos limpiados); mientras dure el combate no vuelve a dibujarse nada")
