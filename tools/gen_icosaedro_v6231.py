#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""gen_icosaedro_v6231.py — LAS TEXTURAS DEL ICOSAEDRO SOLAR (v6.231).

LA CARTA: «crea una 3ra figura geometrica esta vez un icosaedro, el arma se
llamara Icosaedro Solar, ya sabes mismo patron». Sus texturas propias (el
espacio y las estrellas son las copias COMPARTIDAS del cubo; el sol es el
rúnico del mod):

  · Content/Projectiles/Libreria/AristaIcosaedro.png (128×128): EL FILETE
    TRIANGULAR de 1 px — un triángulo equilátero de radio 56 con su primer
    vértice en el eje +x (la fase canónica que resta la geometría), en
    BLANCO PURO como el marco del cubo (el tinte lo pone cada ventana).
  · Content/Weapons/Libreria/IcosaedroSolar.png (40×40): el icono del arma
    — la cara triangular de un dado de veinte, con su triángulo interior y
    sus radios.

Al terminar imprime las muestras que mide el banco del arnés.
"""

import math
import struct
import zlib

PROYECTILES = "AethonMod/Content/Projectiles/Libreria"
ARMAS = "AethonMod/Content/Weapons/Libreria"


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
    pos, anchura, altura, pix = 8, 0, 0, bytearray()
    while pos < len(datos):
        largo, tipo = struct.unpack(">I4s", datos[pos:pos + 8])
        cuerpo = datos[pos + 8:pos + 8 + largo]
        if tipo == b"IHDR":
            anchura, altura = struct.unpack(">II", cuerpo[:8])
        elif tipo == b"IDAT":
            pix += zlib.decompress(cuerpo)
        pos += 12 + largo
    filas, paso = [], 1 + anchura * 4
    for y in range(altura):
        fila = pix[y * paso + 1:(y + 1) * paso]
        filas.append([tuple(fila[x * 4:x * 4 + 4]) for x in range(anchura)])
    return filas


# ── EL FILETE TRIANGULAR DE 1 PX ───────────────────────────────────────────
def gen_arista():
    lado, c, radio = 128, 64.0, 56.0

    # el triángulo canónico: primera esquina en el eje +x
    esquinas = [(c + radio * math.cos(2 * math.pi * k / 3),
                 c + radio * math.sin(2 * math.pi * k / 3)) for k in range(3)]

    def distancia_al_borde(x, y):
        mejor = 1e9
        for k in range(3):
            ax, ay = esquinas[k]
            bx, by = esquinas[(k + 1) % 3]
            abx, aby = bx - ax, by - ay
            t = max(0.0, min(1.0, ((x - ax) * abx + (y - ay) * aby) / (abx * abx + aby * aby)))
            px, py = ax + abx * t, ay + aby * t
            mejor = min(mejor, math.hypot(x - px, y - py))
        return mejor

    px = []
    for y in range(lado):
        fila = []
        for x in range(lado):
            d = distancia_al_borde(x + 0.5, y + 0.5)
            if d <= 0.45:
                a = 255
            elif d <= 1.4:
                a = 150
            elif d <= 2.6:
                a = 45
            else:
                a = 0
            fila.append((255, 255, 255, a))   # BLANCO PURO como el marco del cubo
        px.append(fila)
    escribir_png(f"{PROYECTILES}/AristaIcosaedro.png", px, lado, lado)


# ── EL ICONO DEL ARMA: la cara de un dado de veinte ─────────────────────────
def gen_icono():
    lado = 40
    cx, cy = 20.0, 22.0
    # el triángulo apunta arriba: primer vértice a −90°
    triangulo = [(cx + 16 * math.cos(-math.pi / 2 + 2 * math.pi * k / 3),
                  cy + 16 * math.sin(-math.pi / 2 + 2 * math.pi * k / 3)) for k in range(3)]
    interior = [(cx + 8 * math.cos(-math.pi / 2 + 2 * math.pi * k / 3),
                 cy + 8 * math.sin(-math.pi / 2 + 2 * math.pi * k / 3)) for k in range(3)]

    def distancia_a(px, py, a, b):
        abx, aby = b[0] - a[0], b[1] - a[1]
        t = max(0.0, min(1.0, ((px - a[0]) * abx + (py - a[1]) * aby) / (abx * abx + aby * aby)))
        return math.hypot(px - a[0] - abx * t, py - a[1] - aby * t)

    def borde(puntos, x, y):
        mejor = 1e9
        for k in range(3):
            mejor = min(mejor, distancia_a(x, y, puntos[k], puntos[(k + 1) % 3]))
        return mejor

    def dentro_del(puntos, x, y):
        # polígono convexo: todos los productos cruzados del mismo signo
        signo = 0
        for k in range(3):
            ax, ay = puntos[k]
            bx, by = puntos[(k + 1) % 3]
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

    px = []
    for y in range(lado):
        fila = []
        for x in range(lado):
            xf, yf = x + 0.5, y + 0.5
            d_fuera = borde(triangulo, xf, yf)
            d_dentro = borde(interior, xf, yf)
            # la cara: el triángulo grande relleno claro, su filete, el
            # triángulo interior y sus radios dibujados más claros
            dentro = dentro_del(triangulo, xf, yf)
            if dentro:
                color, a = (170, 148, 235), 90
            else:
                color, a = (0, 0, 0), 0
            if d_fuera <= 1.2:
                color, a = (232, 222, 255), 255
            if d_dentro <= 1.1:
                color, a = (240, 232, 255), 255
            for k in range(3):
                d = distancia_a(xf, yf, triangulo[k], interior[k])
                if d <= 1.0:
                    color, a = (240, 232, 255), 255
            fila.append((color[0], color[1], color[2], a))
        px.append(fila)
    escribir_png(f"{ARMAS}/IcosaedroSolar.png", px, lado, lado)


def muestras():
    print("\n=== MUESTRAS PARA EL ARNÉS ===")
    arista = leer_png(f"{PROYECTILES}/AristaIcosaedro.png")
    opacas = sum(1 for fila in arista for p in fila if p[3] > 128)
    # el punto medio de la primera arista (del vértice +x hacia el siguiente):
    vx, vy = 64 + 56, 64
    bx, by = 64 + 56 * math.cos(2 * math.pi / 3), 64 + 56 * math.sin(2 * math.pi / 3)
    mx, my = int((vx + bx) / 2), int((vy + by) / 2)
    print(f"    arista: opaco {opacas * 100 // (128 * 128)} % · alfa en el centro {arista[64][64][3]}"
          f" · en pleno borde {arista[my][mx][3]} · a 4 px dentro {arista[my - 4][mx][3]}")
    icono = leer_png(f"{ARMAS}/IcosaedroSolar.png")
    con_alfa = sum(1 for fila in icono for p in fila if p[3] > 0)
    print(f"    icono: píxeles con alfa {con_alfa} de 1600 · centro {icono[22][20][3]}")


if __name__ == "__main__":
    gen_arista()
    gen_icono()
    muestras()
