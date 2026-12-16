#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""gen_icono_cubo_v6232.py — EL ICONO DEL CUBO SOLAR, HECHO CUBO.

LA CARTA (v6.232): «a este sprite CuboSolar.png, dale la forma de un cubo
similar a IcosaedroSolar.png y a DodecaedroSolar.png».

El icono viejo era un ALAMBRE: 505 píxeles con alfa, todos blancos puros, un
contorno finísimo de 14 a 22 px de ancho por 38 de alto — no se leía como un
cubo. Sus dos hermanas (tools/gen_dodecaedro_v6230.py y
tools/gen_icosaedro_v6231.py) son CARAS LLENAS: la figura rellena con un tinte
al 90 % de alfa, el filete exterior opaco y un polígono interior con sus
radios. Este icono sigue EXACTAMENTE esa receta, pero con las tres caras que
se ven de un cubo mirado de frente y desde arriba (la silueta es un hexágono
regular y las tres aristas interiores salen del centro):

  · Content/Weapons/Libreria/CuboSolar.png (40×40): el CUBO — la cara superior
    en blanco-azul, la izquierda en azul y la derecha en morado (el sol
    blanco-azul-morado de la casa), cada una al 90 % de alfa; el contorno del
    hexágono y las tres aristas interiores en blanco cálido opaco; y el
    hexágono interior de radio 8 (la mitad), como el polígono interior de sus
    hermanas.

Al terminar imprime LAS MUESTRAS que se miden luego a mano (alfa y color en
los puntos exactos de cada cara, la silueta y el conteo), como siempre en la
casa.
"""

import math
import struct
import zlib

ARMAS = "AethonMod/Content/Weapons/Libreria"


# ── LA SALIDA PNG (RGBA, sin librerías: zlib y a correr) — la de las hermanas ──
def escribir_png(ruta, pixeles, ancho, alto):
    crudos = b""
    for fila in pixeles:
        crudos += b"\x00" + b"".join(struct.pack("4B", *p) for p in fila)

    def trozo(tipo, datos):
        c = struct.pack(">I", len(datos)) + tipo + datos
        return c + struct.pack(">I", zlib.crc32(tipo + datos) & 0xFFFFFFFF)

    png = (b"\x89PNG\r\n\x1a\n"
           + trozo(b"IHDR", struct.pack(">IIBBBBB", ancho, alto, 8, 6, 0, 0, 0))
           + trozo(b"IDAT", zlib.compress(crudos, 9))
           + trozo(b"IEND", b""))
    with open(ruta, "wb") as f:
        f.write(png)
    print(f"[gen] {ruta} · {ancho}×{alto} · {len(png)} B")


def leer_png(ruta):
    with open(ruta, "rb") as f:
        datos = f.read()
    assert datos[:8] == b"\x89PNG\r\n\x1a\n", "no es un PNG"
    pos, idat, ancho, alto = 8, b"", 0, 0
    while pos < len(datos):
        largo = struct.unpack(">I", datos[pos:pos + 4])[0]
        tipo = datos[pos + 4:pos + 8]
        cuerpo = datos[pos + 8:pos + 8 + largo]
        if tipo == b"IHDR":
            ancho, alto = struct.unpack(">II", cuerpo[:8])
        elif tipo == b"IDAT":
            idat += cuerpo
        pos += 12 + largo
    crudos = zlib.decompress(idat)
    paso = ancho * 4 + 1
    return [[tuple(crudos[y * paso + 1 + x * 4: y * paso + 1 + x * 4 + 4]) for x in range(ancho)]
            for y in range(alto)]


def dentro_del(puntos, x, y):
    # polígono convexo: todos los productos cruzados del mismo signo
    signo = 0
    n = len(puntos)
    for k in range(n):
        ax, ay = puntos[k]
        bx, by = puntos[(k + 1) % n]
        cruz = (bx - ax) * (y - ay) - (by - ay) * (x - ax)
        if cruz > 0:
            if signo < 0:
                return False
            signo = 1
        elif cruz < 0:
            if signo > 0:
                return False
            signo = -1
    return True


def distancia_a(px, py, a, b):
    abx, aby = b[0] - a[0], b[1] - a[1]
    t = max(0.0, min(1.0, ((px - a[0]) * abx + (py - a[1]) * aby) / (abx * abx + aby * aby)))
    return math.hypot(px - a[0] - abx * t, py - a[1] - aby * t)


def borde(puntos, x, y):
    return min(distancia_a(x, y, puntos[k], puntos[(k + 1) % len(puntos)]) for k in range(len(puntos)))


def gen_icono():
    lado = 40
    cx, cy = 20.0, 20.5
    # EL HEXÁGONO del cubo visto de frente y desde arriba: primero el vértice
    # de arriba (a −90°) y luego cada 60°.
    exterior = [(cx + 16 * math.cos(-math.pi / 2 + 2 * math.pi * k / 6),
                 cy + 16 * math.sin(-math.pi / 2 + 2 * math.pi * k / 6)) for k in range(6)]
    interior = [(cx + 8 * math.cos(-math.pi / 2 + 2 * math.pi * k / 6),
                 cy + 8 * math.sin(-math.pi / 2 + 2 * math.pi * k / 6)) for k in range(6)]
    # LAS TRES CARAS: superior (0-1-2... con el centro), izquierda y derecha.
    # Vértices del hexágono: 0 arriba · 1 arriba-derecha · 2 abajo-derecha ·
    # 3 abajo · 4 abajo-izquierda · 5 arriba-izquierda.
    centro = (cx, cy)
    cara_superior = [exterior[5], exterior[0], exterior[1], centro]
    cara_izquierda = [exterior[5], centro, exterior[3], exterior[4]]
    cara_derecha = [exterior[1], exterior[2], exterior[3], centro]
    # LOS TINTES del sol blanco-azul-morado: arriba la luz, a la izquierda el
    # azul y a la derecha el morado — el mismo 90 % de alfa de las hermanas.
    tintes = [(cara_superior, (240, 246, 255)), (cara_izquierda, (176, 200, 255)), (cara_derecha, (150, 124, 236))]
    aristas_interiores = [(centro, exterior[5]), (centro, exterior[1]), (centro, exterior[3])]

    px = []
    for y in range(lado):
        fila = []
        for x in range(lado):
            xf, yf = x + 0.5, y + 0.5
            dentro = dentro_del(exterior, xf, yf)
            color, a = (0, 0, 0), 0
            if dentro:
                color, a = tintes[0][1], 90
                for puntos, tinte in tintes:
                    if dentro_del(puntos, xf, yf):
                        color, a = tinte, 90
                        break
            # el contorno del hexágono y las tres aristas interiores: opacos
            if borde(exterior, xf, yf) <= 1.2:
                color, a = (246, 240, 255), 255
            for a1, b1 in aristas_interiores:
                if distancia_a(xf, yf, a1, b1) <= 1.0:
                    color, a = (246, 240, 255), 255
            # el hexágono interior (la mitad del radio), como en las hermanas
            if dentro and borde(interior, xf, yf) <= 1.1:
                color, a = (246, 240, 255), 255
            fila.append((color[0], color[1], color[2], a))
        px.append(fila)
    escribir_png(f"{ARMAS}/CuboSolar.png", px, lado, lado)


def muestras():
    print("\n=== MUESTRAS DEL ICONO (las que se comprueban a mano) ===")
    icono = leer_png(f"{ARMAS}/CuboSolar.png")
    con_alfa = sum(1 for fila in icono for p in fila if p[3] > 0)
    opacos = sum(1 for fila in icono for p in fila if p[3] == 255)
    xs = [x for y, fila in enumerate(icono) for x, p in enumerate(fila) if p[3] > 0]
    ys = [y for y, fila in enumerate(icono) for x, p in enumerate(fila) if p[3] > 0]
    print(f"    40×40 · píxeles con alfa {con_alfa} (las hermanas: 640 y 430) · opacos {opacos}")
    print(f"    silueta x[{min(xs)},{max(xs)}] y[{min(ys)},{max(ys)}]  (ancho {max(xs) - min(xs) + 1} · alto {max(ys) - min(ys) + 1})")
    # el centro exacto de cada cara: superior (20,12) · izquierda (13,26) · derecha (27,26)
    for nombre, (x, y) in (("cara superior", (20, 11)), ("cara izquierda", (13, 26)), ("cara derecha", (27, 26))):
        print(f"    {nombre} en ({x},{y}): {icono[y][x]}")
    # aristas: el centro (20,20) es el vértice de las tres; el contorno arriba (20,5)
    print(f"    vértice central (20,20): {icono[20][20]} · contorno superior (20,5): {icono[5][20]}")
    anchos = []
    for f in range(0, 11):
        y = min(ys) + (max(ys) - min(ys)) * f // 10
        xx = [x for x, p in enumerate(icono[y]) if p[3] > 0]
        anchos.append((min(xx), max(xx)) if xx else None)
    print(f"    anchos por décima de altura: {anchos}")


if __name__ == "__main__":
    gen_icono()
    muestras()
