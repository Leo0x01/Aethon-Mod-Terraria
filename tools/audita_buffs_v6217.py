#!/usr/bin/env python3
"""Audita el tamaño de todos los iconos de buffs del mod (v6.217).

Recorre las clases que heredan de ModBuff, resuelve su textura y mide el PNG.
Reporta cualquier icono distinto de 32x32 (estándar de Terraria).
"""
import os
import re
import sys
from collections import Counter

from PIL import Image

RAIZ = sys.argv[1] if len(sys.argv) > 1 else "/home/z/my-project/mod/Aethon-Mod-Terraria/AethonMod"

# clase -> (archivo, nombre de textura explícito o None)
buffs = []
for dirpath, _dirs, files in os.walk(RAIZ):
    for f in files:
        if not f.endswith(".cs"):
            continue
        ruta = os.path.join(dirpath, f)
        try:
            texto = open(ruta, encoding="utf-8-sig").read()
        except UnicodeDecodeError:
            texto = open(ruta, encoding="latin-1").read()
        for m in re.finditer(r"class\s+(\w+)\s*:\s*ModBuff\b", texto):
            nombre = m.group(1)
            # textura declarada en la clase: Texture => "..."  ó  Texture = "...";  (new(...))
            cuerpo = texto[m.end(): m.end() + 1500]
            mt = re.search(r"override\s+string\s+Texture\s*(?:=>|=)\s*\(?\s*\"([^\"]+)\"", cuerpo)
            buffs.append((nombre, ruta, mt.group(1) if mt else None))

filas = []
for nombre, ruta, tex in sorted(buffs):
    if tex:
        png = os.path.join(RAIZ, tex.replace("AethonMod/", "").replace("/", os.sep) + ".png")
        if not os.path.exists(png):
            png = os.path.join(RAIZ, tex.replace("/", os.sep) + ".png")
    else:
        png = os.path.join(os.path.dirname(ruta), nombre + ".png")
    if not os.path.exists(png):
        filas.append((nombre, "FALTA", png))
        continue
    with Image.open(png) as im:
        filas.append((nombre, "%dx%d" % im.size, os.path.relpath(png, RAIZ)))

conteo = Counter(t for _, t, _ in filas if t != "FALTA")
print("buffs encontrados: %d" % len(filas))
print("tamaños: " + ", ".join("%s x%d" % (t, c) for t, c in conteo.most_common()))
print()
for nombre, tam, ruta in filas:
    marca = "" if tam == "32x32" else "   <-- FUERA DE ESTÁNDAR"
    print("%-32s %-8s %s%s" % (nombre, tam, ruta, marca))
