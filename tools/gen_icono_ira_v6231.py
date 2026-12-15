#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""gen_icono_ira_v6231.py — EL ICONO DEL ARMA IRA DE UN SER EXTERIOR.

40×40: el ojo violeta del exterior con su núcleo blanco incandescente y el
rayo que parte en diagonal — la silueta del conducto en la mano.
"""

import math
import struct
import zlib

RUTA = "AethonMod/Content/Weapons/Libreria/IraDeUnSerExterior.png"
LADO = 40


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
    opacos = sum(1 for fila in pixeles for p in fila if p[3] > 0)
    print(f"[gen] {ruta} · {ancho}×{alto} · {opacos} px con alfa de {ancho * alto}")


def main():
    cx, cy = 16.5, 20.5
    px = []
    for y in range(LADO):
        fila = []
        for x in range(LADO):
            xf, yf = x + 0.5, y + 0.5
            d_ojo = math.hypot(xf - cx, (yf - cy) * 1.15)
            color, alfa = (0, 0, 0), 0
            # EL RAYO: la franja diagonal blanca-violeta que cruza el icono.
            franja = abs((yf - 12.5) - 0.95 * (xf - 12.5)) / 1.36
            if franja <= 1.3:
                color, alfa = (238, 226, 255), 255
            if franja <= 0.55:
                color, alfa = (255, 250, 255), 255
            # EL OJO: el aro violeta oscuro y su núcleo blanco.
            if d_ojo <= 11.5:
                color, alfa = (94, 44, 150), 255
            if d_ojo <= 10.2:
                color, alfa = (140, 78, 208), 255
            if d_ojo <= 6.4:
                color, alfa = (196, 158, 250), 255
            if d_ojo <= 3.4:
                color, alfa = (255, 250, 255), 255
            # el filete del aro
            if 9.6 <= d_ojo <= 11.5:
                color, alfa = (60, 24, 110), 255
            fila.append((color[0], color[1], color[2], alfa))
        px.append(fila)
    escribir_png(RUTA, px, LADO, LADO)


if __name__ == "__main__":
    main()
