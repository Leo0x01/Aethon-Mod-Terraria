#!/usr/bin/env python3
# compara_tmod_v6218.py — v6.218 — ABRE DOS .tmod Y COMPARA SU CONTENIDO.
#   Solo lectura. Responde si dos compilaciones del mod traen los mismos
#   archivos y si cada archivo es idéntico (el .dll incluido). Opcionalmente
#   saca los archivos a una carpeta para compararlos con más detalle.
#   python3 scripts/compara_tmod_v6218.py <a.tmod> <b.tmod> [informe.txt] [carpeta_a] [carpeta_b]
import hashlib
import pathlib
import struct
import sys
import zlib


def cadena(b, pos):
    """Una cadena de BinaryReader: largo con prefijo de 7 bits y luego el texto."""
    n = 0
    desp = 0
    while True:
        x = b[pos]
        pos += 1
        n |= (x & 0x7F) << desp
        if not (x & 0x80):
            break
        desp += 7
    return b[pos:pos + n].decode('utf-8'), pos + n


def abre(ruta):
    """Devuelve (nombre, versión, [(archivo, contenido), …]). El formato es el que lee
    TmodFile.Read en tModLoader: TMOD, versión del juego, hash, firma, largo del bloque,
    nombre, versión del mod, cuántos archivos, la tabla (nombre y dos tamaños por archivo)
    y, después de la tabla, los contenidos uno detrás de otro."""
    b = open(ruta, 'rb').read()
    if b[:4] != b'TMOD':
        raise ValueError('no es un .tmod: ' + ruta)
    pos = 5 + b[4] + 20            # se salta «TMOD», la versión del juego y el hash
    while b[pos] == 0:             # la firma y el relleno, hasta el largo del bloque de datos
        pos += 1
    pos += 4
    nombre, pos = cadena(b, pos)
    version, pos = cadena(b, pos)
    count = struct.unpack_from('<i', b, pos)[0]
    pos += 4
    tabla = []
    for _ in range(count):
        nombre_archivo, pos = cadena(b, pos)
        largo, comprimido = struct.unpack_from('<ii', b, pos)
        pos += 8
        tabla.append((nombre_archivo, largo, comprimido))
    archivos = []
    for nombre_archivo, largo, comprimido in tabla:
        crudo = b[pos:pos + comprimido]
        pos += comprimido
        contenido = None
        if comprimido == largo:
            contenido = crudo          # guardado tal cual: comprimir no lo reducía
        else:
            for ventana in (-15, 15):  # deflate crudo o con cabecera zlib
                try:
                    candidato = zlib.decompressobj(ventana).decompress(crudo)
                except zlib.error:
                    continue
                if len(candidato) == largo:
                    contenido = candidato
                    break
        if contenido is None or len(contenido) != largo:
            raise ValueError('%s: no se pudo descomprimir (se esperaban %d B)' % (nombre_archivo, largo))
        archivos.append((nombre_archivo, contenido))
    if pos != len(b):
        raise ValueError('quedaron %d B sin leer en %s' % (len(b) - pos, ruta))
    return nombre, version, archivos


def main():
    a, b = sys.argv[1], sys.argv[2]
    salida = open(sys.argv[3], 'w', encoding='utf-8') if len(sys.argv) > 3 else sys.stdout
    na, va, fa = abre(a)
    nb, vb, fb = abre(b)
    da = {n: c for n, c in fa}
    db = {n: c for n, c in fb}

    def decir(s=''):
        print(s, file=salida)

    def md5(c):
        return hashlib.md5(c).hexdigest()

    decir('A: %s %s · %d archivos · %d B · md5 %s' % (na, va, len(fa), pathlib.Path(a).stat().st_size, md5(open(a, 'rb').read())))
    decir('B: %s %s · %d archivos · %d B · md5 %s' % (nb, vb, len(fb), pathlib.Path(b).stat().st_size, md5(open(b, 'rb').read())))
    solo_a = sorted(set(da) - set(db))
    solo_b = sorted(set(db) - set(da))
    decir('Solo en A: %d · Solo en B: %d' % (len(solo_a), len(solo_b)))
    for n in solo_a[:40]:
        decir('   solo A · %s (%d B)' % (n, len(da[n])))
    for n in solo_b[:40]:
        decir('   solo B · %s (%d B)' % (n, len(db[n])))
    distintos = [n for n in sorted(set(da) & set(db)) if md5(da[n]) != md5(db[n])]
    iguales = len(set(da) & set(db)) - len(distintos)
    decir('En los dos: %d archivos · idénticos: %d · distintos: %d' % (len(set(da) & set(db)), iguales, len(distintos)))
    for n in distintos[:60]:
        decir('   distinto · %s · A %d B · B %d B (diferencia %+d B)' % (n, len(da[n]), len(db[n]), len(db[n]) - len(da[n])))
    if len(distintos) > 60:
        decir('   … y %d más' % (len(distintos) - 60))
    if salida is not sys.stdout:
        salida.close()
        print('informe escrito:', sys.argv[3])
    for ficheros, carpeta in ((fa, sys.argv[4] if len(sys.argv) > 4 else None), (fb, sys.argv[5] if len(sys.argv) > 5 else None)):
        if carpeta:
            raiz = pathlib.Path(carpeta)
            raiz.mkdir(parents=True, exist_ok=True)
            for n, c in ficheros:
                destino = raiz / n
                destino.parent.mkdir(parents=True, exist_ok=True)
                destino.write_bytes(c)
            print('sacados %d archivos a %s' % (len(ficheros), carpeta))


if __name__ == '__main__':
    main()
