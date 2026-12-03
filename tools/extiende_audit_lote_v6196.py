#!/usr/bin/env python3
"""extiende_audit_lote_v6196.py — T5b: el gate de lotes deja de auditar 4
métodos elegidos a mano y pasa a auditar TODOS los PreDraw/PostDraw/Draw de
proyectiles y NPCs del mod (los 13 marcados + los 56 pendientes de la carta).
Genera la lista por escaneo (sin registro manual) y actualiza AUDITADOS."""

import os
import re

RAIZ = "AethonMod/"
AUDIT = "tools/audit_lote_v6195.py"

# ── 1. escanea todos los métodos de dibujo de la casa ──
# Un PreDraw/PostDraw de ModProjectile/ModNPC ENTRA con el lote de vanilla
# abierto y DEBE salir abierto (la lección v6.50.11); los Draw privados
# entran y salen cerrados (los abre su dueño).
entradas = []          # (archivo, Clase.Metodo, entrada, salida)
for dirpath, _, archivos in os.walk(RAIZ):
    for nombre in archivos:
        if not nombre.endswith(".cs"):
            continue
        ruta = os.path.join(dirpath, nombre)
        # el gate añade RAIZ por su cuenta: la ruta va RELATIVA a AethonMod/
        ruta_rel = os.path.relpath(ruta, RAIZ).replace(os.sep, "/")
        texto = open(ruta, encoding="utf-8-sig").read()
        # cada clase del archivo con sus overrides de dibujo
        for m in re.finditer(
                r"(?:private|internal|public|protected)(?:\s+static)?\s+"
                r"(?:override\s+)?(?:bool|void)\s+(PreDraw|PostDraw|Draw)\s*\(",
                texto):
            metodo = m.group(1)
            # la clase que lo contiene: el último «class X» antes del match
            clase_m = None
            for c in re.finditer(r"class\s+([A-Za-z_][A-Za-z0-9_]*)", texto[:m.start()]):
                clase_m = c.group(1)
            if clase_m is None:
                continue
            # solo clases de la casa que dibujan (proyectiles, NPCs, renders)
            if metodo == "Draw":
                # los Draw privados de render: cerrado→cerrado
                entradas.append((ruta_rel, f"{clase_m}.{metodo}", "cerrado", "cerrado"))
            else:
                entradas.append((ruta_rel, f"{clase_m}.{metodo}", "abierto", "abierto"))

# deduplica y ordena
vistos = set()
lista = []
for e in entradas:
    if e in vistos:
        continue
    vistos.add(e)
    lista.append(e)
lista.sort()
print(f"[escaneo] {len(lista)} métodos de dibujo (PreDraw/PostDraw/Draw)")

# ── 2. reescribe AUDITADOS en el gate ──
texto = open(AUDIT, encoding="utf-8").read()
cuerpo = "AUDITADOS = [\n"
for ruta, firma, ent, sal in lista:
    cuerpo += f'    ("{ruta}", "{firma}", "{ent}", "{sal}"),\n'
cuerpo += "]"

viejo = re.search(r"AUDITADOS = \[.*?\n\]", texto, re.S)
if not viejo:
    raise SystemExit("[falta] el bloque AUDITADOS")
texto = texto[:viejo.start()] + cuerpo + texto[viejo.end():]
open(AUDIT, "w", encoding="utf-8").write(texto)
print(f"[ok] AUDITADOS del gate: {len(lista)} métodos")
