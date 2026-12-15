#!/usr/bin/env python3
# extrae_tmod.py — v6.227 — saca los archivos que lleva dentro un .tmod.
#
#   python3 tools/extrae_tmod.py <mod.tmod> <carpeta de salida> [trozo del nombre]
#
# Disposición de un .tmod de tModLoader 1.4.4: cabecera «TMOD» + versión
# (cadena de BinaryWriter) + hash de 20 bytes + firma; después una TABLA con
# una línea por archivo — nombre (cadena de BinaryWriter), longitud (int32),
# longitud comprimida (int32) — y, al final de la tabla, los datos de cada
# archivo seguidos, en deflate sin cabecera. En vez de fiarse de la cabecera
# (cambia entre versiones), se busca dónde empieza una tabla coherente y se
# comprueba que los datos cuadran con ella. Sirve para recuperar
# localización, descripción y el DLL cuando solo queda el binario compilado.
import pathlib
import struct
import sys
import zlib


def lee_cadena(datos, pos):
    n = 0
    cambio = 0
    while True:
        b = datos[pos]
        pos += 1
        n |= (b & 0x7F) << cambio
        if not b & 0x80:
            break
        cambio += 7
        if cambio > 28:
            raise ValueError("cadena demasiado larga")
    nombre = datos[pos:pos + n].decode("utf-8")
    if len(nombre.encode("utf-8")) != n:
        raise ValueError("nombre truncado")
    return nombre, pos + n


def nombre_valido(nombre):
    # «Info» y «LICENSE» no llevan ni punto ni barra: solo se exige texto imprimible.
    return 0 < len(nombre) <= 300 and all(32 <= ord(c) < 127 for c in nombre)


def lee_tabla(datos, pos):
    entradas = []
    while pos + 8 < len(datos):
        try:
            nombre, sig = lee_cadena(datos, pos)
        except (ValueError, IndexError, UnicodeDecodeError):
            break
        if not nombre_valido(nombre):
            break
        largo, comprimido = struct.unpack_from("<ii", datos, sig)
        if largo <= 0 or comprimido <= 0 or comprimido > len(datos):
            break
        entradas.append((nombre, largo, comprimido))
        pos = sig + 8
    return entradas, pos


def main():
    if len(sys.argv) < 3:
        print(__doc__)
        return 2
    origen = pathlib.Path(sys.argv[1])
    destino = pathlib.Path(sys.argv[2])
    trozo = sys.argv[3] if len(sys.argv) > 3 else ""
    datos = origen.read_bytes()
    tabla = None
    for pos in range(0, min(len(datos), 4096)):
        entradas, fin = lee_tabla(datos, pos)
        if len(entradas) >= 5 and fin + sum(e[2] for e in entradas) == len(datos):
            tabla = entradas
            break
    if tabla is None:
        print("no se encontró una tabla de archivos coherente")
        return 1
    puntero = fin
    sacados = 0
    for nombre, largo, comprimido in tabla:
        bloque = datos[puntero:puntero + comprimido]
        puntero += comprimido
        try:
            contenido = zlib.decompressobj(-15).decompress(bloque)
        except zlib.error:
            # Un archivo que no gana nada comprimiéndose (LICENSE, icon.png…) va tal cual.
            contenido = bloque
        if len(contenido) != largo:
            print(f"LONGITUD DISTINTA en {nombre}: {len(contenido)} ≠ {largo}")
            return 1
        if trozo and trozo not in nombre:
            continue
        ruta = destino / nombre
        if ".." in ruta.parts:
            continue
        ruta.parent.mkdir(parents=True, exist_ok=True)
        ruta.write_bytes(contenido)
        sacados += 1
        print(f"{largo:>10} B  {nombre}")
    print(f"{len(tabla)} archivos en el .tmod · extraídos {sacados} en {destino}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
