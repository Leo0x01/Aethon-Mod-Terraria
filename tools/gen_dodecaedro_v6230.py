#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""gen_dodecaedro_v6230.py — EL DODECAEDRO SOLAR, SUS TEXTURAS.

LA CARTA (v6.230): «crea una nueva versión… en vez de ser un cubo será un
Dodecaedro y el arma se llamará Dodecaedro Solar». Genera las siete texturas
del arma nueva, todas con vocabulario propio (nada heredado del cubo):

  · Content/Projectiles/Libreria/EspacioDodecaedro.png (256×256): la nebulosa
    CÁLIDA de las ventanas — índigo profundo con nubes de oro, periódica en
    ambos ejes (las ventanas muestrean con wrap).
  · Content/Projectiles/Libreria/EstrellasDodecaedro.png (256×256): el campo
    de estrellas en alfa, blanco cálido.
  · Content/Projectiles/Libreria/AristaDodecaedro.png (128×128): EL FILETE
    PENTAGONAL de 1 px — un pentágono regular de radio 56 con su primera
    esquina en el eje +x (la fase canónica que resta la geometría) y el
    centro transparente.
  · Content/Projectiles/Libreria/SuperficieDodecaedro.png (256×128): la
    superficie del sol, equirectangular y periódica en longitud — grano de
    ámbar, oro y blanco cálido, SIN un solo azul dominante.
  · Content/Projectiles/Libreria/DodecaedroSolarProyectil.png (128×128): el
    DISCO de la vía 2D — blanco cálido al centro, oro, ámbar en el limbo.
  · Content/Weapons/Libreria/DodecaedroSolar.png (40×40): el icono del arma —
    la cara frontal de un dado de doce, pentágono con su pentágono interior.
  · Content/Projectiles/Libreria/PixelDorado.png (2×2): el píxel plano de las
    líneas de 1 px de la vía 2D.

Al terminar imprime LAS MUESTRAS que mide el banco (alfa y color en los
puntos exactos de los auditores) para escribir los umbrales con números
reales, como siempre en la casa.
"""

import math
import struct
import zlib

PROYECTILES = "AethonMod/Content/Projectiles/Libreria"
ARMAS = "AethonMod/Content/Weapons/Libreria"


# ── LA SALIDA PNG (RGBA, sin librerías: zlib y a correr) ───────────────────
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


def mezcla(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))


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


# ── LA NEBULOSA CÁLIDA (periódica en ambos ejes) ────────────────────────────
def gen_espacio():
    w, h = 256, 256

    def campo(x, y):
        v = 0.0
        v += 0.40 * math.sin(2 * math.pi * (2 * x / w) + 1.3 * math.sin(2 * math.pi * 3 * y / h))
        v += 0.26 * math.sin(2 * math.pi * (5 * x / w + 3 * y / h))
        v += 0.18 * math.sin(2 * math.pi * (2 * y / h) + 2.4 * math.sin(2 * math.pi * x / w))
        v += 0.12 * math.sin(2 * math.pi * (9 * x / w + 5 * y / h))
        return max(0.0, min(1.0, 0.5 + v * 0.6))

    # la rampa: índigo profundo → marrón noche → brasa → oro apagado
    rampa = [(26, 22, 46), (52, 38, 66), (96, 66, 70), (156, 110, 84), (206, 158, 96)]
    px = []
    for y in range(h):
        fila = []
        for x in range(w):
            f = campo(x, y) * (len(rampa) - 1)
            i = min(len(rampa) - 2, int(f))
            fila.append((*mezcla(rampa[i], rampa[i + 1], f - i), 255))
        px.append(fila)
    escribir_png(f"{PROYECTILES}/EspacioDodecaedro.png", px, w, h)


# ── EL CAMPO DE ESTRELLAS (máscara de alfa) ────────────────────────────────
def gen_estrellas():
    w, h = 256, 256
    px = [[(0, 0, 0, 0)] * w for _ in range(h)]
    rng = _rng(6230)
    for _ in range(210):
        cx, cy = rng() * w, rng() * h
        radio = rng() * 1.6 + 0.7
        brillo = int(rng() * 90 + 165)
        for y in range(int(cy - 4), int(cy + 5)):
            for x in range(int(cx - 4), int(cx + 5)):
                if not (0 <= x < w and 0 <= y < h):
                    continue
                d = math.hypot(x + 0.5 - cx, y + 0.5 - cy)
                a = int(brillo * max(0.0, 1 - d / radio) ** 1.6)
                if a > px[y % h][x % w][3]:
                    px[y % h][x % w] = (255, 250, 235, min(255, a))
    escribir_png(f"{PROYECTILES}/EstrellasDodecaedro.png", px, w, h)


def _rng(semilla):
    """Un generador lineal mínimo y determinista, sin numpy."""
    estado = semilla

    def siguiente():
        nonlocal estado
        estado = (estado * 1103515245 + 12345) & 0x7FFFFFFF
        return estado / 0x7FFFFFFF
    return siguiente


# ── EL FILETE PENTAGONAL DE 1 PX ───────────────────────────────────────────
def gen_arista():
    lado, c, radio = 128, 64.0, 56.0

    # el pentágono canónico: primera esquina en el eje +x
    esquinas = [(c + radio * math.cos(2 * math.pi * k / 5),
                 c + radio * math.sin(2 * math.pi * k / 5)) for k in range(5)]

    def distancia_al_borde(x, y):
        mejor = 1e9
        for k in range(5):
            ax, ay = esquinas[k]
            bx, by = esquinas[(k + 1) % 5]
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
            fila.append((255, 255, 255, a))
        px.append(fila)
    escribir_png(f"{PROYECTILES}/AristaDodecaedro.png", px, lado, lado)


# ── LA SUPERFICIE DEL SOL DORADO (equirectangular, periódica en longitud) ──
def gen_superficie():
    w, h = 256, 128

    def campo(x, y):
        v = 0.0
        v += 0.44 * math.sin(2 * math.pi * (3 * x / w) + 1.9 * math.sin(2 * math.pi * 2 * y / h))
        v += 0.24 * math.sin(2 * math.pi * (7 * x / w + 0.7 * y / h))
        v += 0.18 * math.sin(2 * math.pi * (11 * x / w) + 3.1 * math.sin(2 * math.pi * y / h))
        v += 0.12 * math.sin(2 * math.pi * (5 * y / h + 4 * x / w))
        v += 0.08 * math.sin(2 * math.pi * (17 * x / w + 3 * y / h))
        return max(0.0, min(1.0, 0.5 + v * 0.54))

    # la rampa: ámbar profundo → oro → blanco cálido (sin un solo azul)
    rampa = [(196, 122, 58), (228, 168, 92), (250, 205, 130), (255, 238, 192)]

    # EL TRAMADO BAYER 8×8 (su periodo divide a la hoja: la costura empalma)
    bayer = [[0, 32, 8, 40, 2, 34, 10, 42],
             [48, 16, 56, 24, 50, 18, 58, 26],
             [12, 44, 4, 36, 14, 46, 6, 38],
             [60, 28, 52, 20, 62, 30, 54, 22],
             [3, 35, 11, 43, 1, 33, 9, 41],
             [51, 19, 59, 27, 49, 17, 57, 25],
             [15, 47, 7, 39, 13, 45, 5, 37],
             [63, 31, 55, 23, 61, 29, 53, 21]]

    px = []
    for y in range(h):
        fila = []
        for x in range(w):
            f = campo(x, y) * (len(rampa) - 1)
            i = min(len(rampa) - 2, int(f))
            base = mezcla(rampa[i], rampa[i + 1], f - i)
            g = (bayer[y & 7][x & 7] - 32) * 0.09
            tramado = tuple(max(0, min(255, int(round(v + g)))) for v in base)
            fila.append((*tramado, 255))
        px.append(fila)
    escribir_png(f"{PROYECTILES}/SuperficieDodecaedro.png", px, w, h)


# ── EL DISCO DE LA VÍA 2D ──────────────────────────────────────────────────
BLANCO = (255, 252, 244)
ORO = (255, 218, 130)
AMBAR = (255, 166, 64)


def gen_disco():
    lado, c = 128, 64

    def color(r):
        if r <= 28:
            return BLANCO
        if r <= 38:
            return mezcla(BLANCO, ORO, (r - 28) / 10)
        if r <= 46:
            return mezcla(ORO, AMBAR, (r - 38) / 8)
        return AMBAR

    def alfa(r):
        if r <= 48:
            return 255
        t = min(1.0, (r - 48) / 15)
        return int(round(255 * (1 - t * t)))

    px = []
    for y in range(lado):
        fila = []
        for x in range(lado):
            r = math.hypot(x - c, y - c)
            fila.append((*color(r), alfa(r)))
        px.append(fila)
    escribir_png(f"{PROYECTILES}/DodecaedroSolarProyectil.png", px, lado, lado)


# ── EL ICONO DEL ARMA: la cara de un dado de doce ──────────────────────────
def gen_icono():
    lado = 40
    cx, cy = 20.0, 20.0
    pentagono = [(cx + 15 * math.cos(-math.pi / 2 + 2 * math.pi * k / 5),
                  cy + 15 * math.sin(-math.pi / 2 + 2 * math.pi * k / 5)) for k in range(5)]
    interior = [(cx + 7.5 * math.cos(-math.pi / 2 + 2 * math.pi * k / 5),
                 cy + 7.5 * math.sin(-math.pi / 2 + 2 * math.pi * k / 5)) for k in range(5)]

    def distancia_a(px, py, a, b):
        abx, aby = b[0] - a[0], b[1] - a[1]
        t = max(0.0, min(1.0, ((px - a[0]) * abx + (py - a[1]) * aby) / (abx * abx + aby * aby)))
        return math.hypot(px - a[0] - abx * t, py - a[1] - aby * t)

    def dentro_del(puntos, x, y):
        # polígono convexo: todos los productos cruzados del mismo signo
        signo = 0
        for k in range(5):
            ax, ay = puntos[k]
            bx, by = puntos[(k + 1) % 5]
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

    def borde(puntos, x, y):
        mejor = 1e9
        for k in range(5):
            mejor = min(mejor, distancia_a(x, y, puntos[k], puntos[(k + 1) % 5]))
        return mejor

    px = []
    for y in range(lado):
        fila = []
        for x in range(lado):
            xf, yf = x + 0.5, y + 0.5
            d_fuera = borde(pentagono, xf, yf)
            d_dentro = borde(interior, xf, yf)
            # la cara: el pentágono grande relleno de oro, su filete, el
            # pentágono interior y sus radios dibujados más claros
            dentro = dentro_del(pentagono, xf, yf)
            if dentro:
                color, a = (255, 205, 120), 90
            else:
                color, a = (0, 0, 0), 0
            if d_fuera <= 1.2:
                color, a = (255, 240, 200), 255
            if d_dentro <= 1.1:
                color, a = (255, 246, 214), 255
            for k in range(5):
                d = distancia_a(xf, yf, pentagono[k], interior[k])
                if d <= 1.0:
                    color, a = (255, 246, 214), 255
            fila.append((color[0], color[1], color[2], a))
        px.append(fila)
    escribir_png(f"{ARMAS}/DodecaedroSolar.png", px, lado, lado)


def gen_pixel():
    px = [[(255, 255, 255, 255)] * 2 for _ in range(2)]
    escribir_png(f"{PROYECTILES}/PixelDorado.png", px, 2, 2)


# ── LAS MUESTRAS PARA EL BANCO ────────────────────────────────────────────
def muestras():
    print("\n=== MUESTRAS PARA EL ARNÉS (copiar los umbrales de ahí) ===")
    disco = leer_png(f"{PROYECTILES}/DodecaedroSolarProyectil.png")
    c = 64
    for nombre, x, y in [("centro", c, c), ("a 32 px", c + 32, c), ("a 48 px", c + 48, c),
                         ("a 56 px", c + 56, c), ("última col", 127, c), ("y al borde", c, 127)]:
        r, g, b, a = disco[y][x]
        print(f"    disco {nombre:11} rgba {r}/{g}/{b} · alfa {a}")
    niveles = len({p[3] for fila in disco for p in fila})
    print(f"    disco: niveles de alfa {niveles}")

    sup = leer_png(f"{PROYECTILES}/SuperficieDodecaedro.png")
    luma_min, luma_max, azules, colores = 999, 0, 0, set()
    for fila in sup:
        for (r, g, b, a) in fila:
            luma = (r + g + b) // 3
            luma_min, luma_max = min(luma_min, luma), max(luma_max, luma)
            colores.add((r, g, b))
            if b > r + 12:
                azules += 1
    costura = sum(abs(sup[y][255][i] - sup[y][0][i]) for y in range(128) for i in range(3)) / (3 * 128)
    print(f"    superficie: luma {luma_min}–{luma_max} · colores {len(colores)} · azules {azules} · costura {costura:.2f}")
    r, g, b, _ = sup[64][128]
    print(f"    superficie centro (128,64) rgba {r}/{g}/{b}")

    arista = leer_png(f"{PROYECTILES}/AristaDodecaedro.png")
    opacas = sum(1 for fila in arista for p in fila if p[3] > 128)
    # el punto medio de la primera arista (del vértice +x hacia el siguiente):
    vx, vy = 64 + 56, 64
    bx, by = 64 + 56 * math.cos(2 * math.pi / 5), 64 + 56 * math.sin(2 * math.pi / 5)
    mx, my = int((vx + bx) / 2), int((vy + by) / 2)
    print(f"    arista: opaco {opacas * 100 // (128 * 128)} % · alfa en el centro {arista[64][64][3]}"
          f" · alfa en pleno borde {arista[my][mx][3]} · a 4 px dentro {arista[my][mx - 4][3]}"
          f" · alfa en el vértice {arista[64][120][3]}")

    espacio = leer_png(f"{PROYECTILES}/EspacioDodecaedro.png")
    estrella = leer_png(f"{PROYECTILES}/EstrellasDodecaedro.png")
    con_alfa = sum(1 for fila in estrella for p in fila if p[3] > 0)
    print(f"    espacio: rgba centro {espacio[128][128]} · esquina {espacio[0][0]}")
    print(f"    estrellas: píxeles con alfa {con_alfa} · luma máximo {max((p[3] for fila in estrella for p in fila))}")

    icono = leer_png(f"{ARMAS}/DodecaedroSolar.png")
    opacas = sum(1 for fila in icono for p in fila if p[3] > 0)
    r, g, b, a = icono[20][5]
    print(f"    icono: píxeles con alfa {opacas} de 1600 · vértice {r}/{g}/{b}/{a} · centro {icono[20][20][3]}")


if __name__ == "__main__":
    # v6.231 — el espacio y las estrellas son LOS MISMOS del cubo (copias con
    # nombres compartidos) y el sol rúnico del mod jubó al disco y a la
    # superficie: aquí solo viven las texturas PROPIAS del dodecaedro.
    gen_arista()
    gen_icono()
    gen_pixel()
    print("[gen] el espacio y las estrellas: las copias compartidas del cubo")
