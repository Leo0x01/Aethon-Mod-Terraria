#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# extrae_tmod_v6205.py — saca UNA entrada del .tmod (descompresa) a un archivo.
# Uso: python3 -I tools/extrae_tmod_v6205.py <tmod> <patrón_del_nombre> <salida>
import sys
import zlib

sys.path.insert(0, 'tools')
from parse_tmod import parse  # noqa: E402

tmod, patron, salida = sys.argv[1], sys.argv[2], sys.argv[3]
_, _, _, entries, tend, _ = parse(tmod)
# el orden de las entradas = el orden de los blobs tras la tabla
datos = open(tmod, 'rb').read()
o = tend
for p, raw, comp in entries:
    if patron in p:
        trozo = datos[o:o + comp]
        blob = trozo if comp == raw else zlib.decompress(trozo, -15)   # deflate crudo (la convención del .tmod)
        open(salida, 'wb').write(blob)
        print('%s → %s (%d B descomprimido)' % (p, salida, len(blob)))
        break
    o += comp
else:
    print('no encontré %r' % patron)
    sys.exit(1)
