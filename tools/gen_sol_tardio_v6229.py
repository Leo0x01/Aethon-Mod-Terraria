#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""gen_sol_tardio_v6229.py — EL SOL BLANCO-AZUL-MORADO Y EL MARCO DE 1 PX.

LA CARTA (v6.229): «la bola de luz no se ve bien, así que es mejor
sustituirla por un Sol, ya tenemos soles en nuestro proyecto, que sea uno
blanco, azul, morado» y «las caras del cubo tienen bordes muy gruesos,
deben ser bordes de 1 pixel».

Genera TRES texturas del cubo del Metrónomo Tardío:

  · Content/Projectiles/Libreria/MetronomoTardioProyectil.png (128×128):
    EL DISCO de la vía 2D — blanco al centro, azul en el medio, morado en
    el limbo, con el mismo perfil de alfa de siempre (cuerpo macizo hasta
    48 px del centro y fundido hasta el borde).
  · Content/Projectiles/Libreria/SuperficieSolarTardia.png (256×128):
    LA SUPERFICIE de la esfera 3D (equirectangular, 2:1, periódica en
    longitud — la última columna empalma con la primera): granos blancos
    y azules sobre un fondo morado, SIN un solo verde.
  · Content/Projectiles/Libreria/MarcoTardio.png (128×128): EL MARCO de
    1 PX — un filete blanco de UN texel en el borde de la hoja con un
    solo peldaño de suavizado (el marco viejo traía un aro blanco de 7 px
    y una pluma oscura de 9: eso eran los «bordes muy gruesos» de la
    carta). En una cara de 105 px, un texel de una hoja de 128 pinta
    MENOS de un píxel de pantalla: un filete fino de verdad.

Al terminar imprime LAS MUESTRAS que mide el arnés (alfa y color en los
mismos puntos que Nucleo224b, Superficie224b y Marco224b) para escribir
los umbrales del banco con números reales, como siempre en la casa.
"""

import math
import struct
import zlib

RAIZ = "AethonMod/Content/Projectiles/Libreria"


# ── LA SALIDA PNG (RGBA, sin librerías: zlib y a correr) ───────────────────
def escribir_png(ruta, pixeles, ancho, alto):
    """pixeles: lista de filas, cada fila una lista de (r, g, b, a)."""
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


def mezcla(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))


# ── LOS COLORES DEL SOL NUEVO ───────────────────────────────────────────────
BLANCO = (255, 255, 255)      # el núcleo
AZUL = (150, 190, 255)        # el anillo del medio
MORADO = (165, 95, 235)       # el limbo


def color_del_disco(r):
    """El color del disco según la distancia al centro."""
    if r <= 28:
        return BLANCO
    if r <= 38:
        return mezcla(BLANCO, AZUL, (r - 28) / 10)
    if r <= 46:
        return mezcla(AZUL, MORADO, (r - 38) / 8)
    return MORADO


def alfa_del_disco(r):
    """El perfil de SIEMPRE: macizo hasta 48 px, fundido suave hasta 63."""
    if r <= 48:
        return 255
    t = min(1.0, (r - 48) / 15)
    return int(round(255 * (1 - t * t)))


def gen_disco():
    lado, c = 128, 64
    px = []
    for y in range(lado):
        fila = []
        for x in range(lado):
            r = math.hypot(x - c, y - c)
            fila.append((*color_del_disco(r), alfa_del_disco(r)))
        px.append(fila)
    escribir_png(f"{RAIZ}/MetronomoTardioProyectil.png", px, lado, lado)


# ── LA SUPERFICIE: grano blanco-azul sobre morado, periódica en longitud ───
def gen_superficie():
    w, h = 256, 128
    # el campo: ondas periódicas en x (frecuencias enteras) para que la
    # costura de longitud empalme sola, y bandas en y como la granulación
    def campo(x, y):
        v = 0.0
        v += 0.42 * math.sin(2 * math.pi * (3 * x / w) + 1.9 * math.sin(2 * math.pi * 2 * y / h))
        v += 0.24 * math.sin(2 * math.pi * (7 * x / w + 0.7 * y / h))
        v += 0.18 * math.sin(2 * math.pi * (11 * x / w) + 3.1 * math.sin(2 * math.pi * y / h))
        v += 0.12 * math.sin(2 * math.pi * (5 * y / h + 4 * x / w))
        v += 0.08 * math.sin(2 * math.pi * (17 * x / w + 3 * y / h))
        return max(0.0, min(1.0, 0.5 + v * 0.52))

    # la rampa: morado profundo → azul → azul claro → blanco (sin verdes)
    rampa = [(175, 122, 240), (150, 186, 250), (188, 216, 255), (248, 248, 254)]

    # EL TRAMADO BAYER 8×8: unos pocos niveles por píxel que rompen las bandas
    # del campo de ondas (el grano de la fotosfera). Su periodo (8) divide al
    # ancho de la hoja: la última columna empalma con la primera igual.
    bayer = [[0, 32, 8, 40, 2, 34, 10, 42],
             [48, 16, 56, 24, 50, 18, 58, 26],
             [12, 44, 4, 36, 14, 46, 6, 38],
             [60, 28, 52, 20, 62, 30, 54, 22],
             [3, 35, 11, 43, 1, 33, 9, 41],
             [51, 19, 59, 27, 49, 17, 57, 25],
             [15, 47, 7, 39, 13, 45, 5, 37],
             [63, 31, 55, 23, 61, 29, 53, 21]]

    def color_de(v, x, y):
        base = rampa[0]
        f = v * (len(rampa) - 1)
        i = min(len(rampa) - 2, int(f))
        base = mezcla(rampa[i], rampa[i + 1], f - i)
        g = (bayer[y & 7][x & 7] - 32) * 0.09   # −2,9 … +2,8 por canal
        return tuple(max(0, min(255, int(round(c + g)))) for c in base)

    px = []
    for y in range(h):
        fila = []
        for x in range(w):
            fila.append((*color_de(campo(x, y), x, y), 255))
        px.append(fila)
    escribir_png(f"{RAIZ}/SuperficieSolarTardia.png", px, w, h)


# ── EL MARCO DE 1 PX ───────────────────────────────────────────────────────
def gen_marco():
    lado = 128
    # los peldaños del filete: 255, 170, 60, 12 y nada — UN texel de línea
    # con un solo escalón de suavizado para el muestreo lineal.
    escalones = [255, 170, 60, 12]
    px = []
    for y in range(lado):
        fila = []
        for x in range(lado):
            d = min(x, lado - 1 - x, y, lado - 1 - y)
            a = escalones[d] if d < len(escalones) else 0
            fila.append((255, 255, 255, a))
        px.append(fila)
    escribir_png(f"{RAIZ}/MarcoTardio.png", px, lado, lado)


# ── LAS MUESTRAS DEL ARNÉS (los mismos puntos que miden los auditores) ────
def leer_png(ruta):
    with open(ruta, "rb") as f:
        datos = f.read()
    pos,anchura,altura, pix = 8, 0, 0, bytearray()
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


def muestras():
    print("\n=== MUESTRAS PARA EL ARNÉS (copiar los umbrales de ahí) ===")

    disco = leer_png(f"{RAIZ}/MetronomoTardioProyectil.png")
    c = 64
    puntos = [("centro", c, c), ("a 32 px", c + 32, c), ("a 48 px", c + 48, c),
              ("a 56 px", c + 56, c), ("a 60 px", c + 60, c), ("última col", 127, c),
              ("y a 56", c, c + 56), ("y al borde", c, c + 63)]
    print("· Núcleo (el disco de la vía 2D):")
    for nombre, x, y in puntos:
        r, g, b, a = disco[y][x]
        print(f"    {nombre:11} rgba {r}/{g}/{b} · alfa {a}")
    niveles = len({p[3] for fila in disco for p in fila})
    con_alfa = sum(1 for fila in disco for p in fila if p[3] > 0)
    print(f"    niveles de alfa {niveles} · con alfa {con_alfa}")

    sup = leer_png(f"{RAIZ}/SuperficieSolarTardia.png")
    luma_min, luma_max = 999, 0
    verdes = 0
    colores = set()
    for fila in sup:
        for (r, g, b, a) in fila:
            luma = (r + g + b) // 3
            luma_min, luma_max = min(luma_min, luma), max(luma_max, luma)
            colores.add((r, g, b))
            if g > r + 15 and g > b + 15:
                verdes += 1
    costura = sum(abs(sup[y][255][i] - sup[y][0][i]) for y in range(128) for i in range(3)) / (3 * 128)
    r, g, b, _ = sup[64][128]
    print("· Superficie (la esfera 3D):")
    print(f"    luma {luma_min}–{luma_max} · colores {len(colores)} · verdes {verdes} · costura {costura:.2f}")
    print(f"    centro (128,64) rgba {r}/{g}/{b}")

    marco = leer_png(f"{RAIZ}/MarcoTardio.png")
    opacas = sum(1 for fila in marco for p in fila if p[3] > 128)
    fila_alphas = [marco[64][x][3] for x in range(8)]
    print("· Marco (el borde de 1 px):")
    print(f"    opaco {opacas * 100 // (128 * 128)} % · alfa del borde hacia dentro {fila_alphas}")
    print(f"    centro {marco[64][64][3]} · a 8 del centro {marco[64][72][3]} · espejo {marco[64][56][3]}")


if __name__ == "__main__":
    gen_disco()
    gen_superficie()
    gen_marco()
    muestras()
