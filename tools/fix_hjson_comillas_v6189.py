#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
fix_hjson_comillas_v6189.py — PARCHÉ DE FORMATO para lo que dejó la cirugía
(cirugia_dialogos_devorar_v6189.py) en los 3 .hjson.

EL PORQUÉ: la cirugía escribió sus 46 valores por idioma como '''texto''' de
UNA sola línea. Ese formato NO existía en la casa (HEAD: 0 usos) y no se pudo
verificar contra el HjsonSharp que usa tML en el build real (no hay DLL
local). La casa YA usa cadenas JSON entre comillas dobles (78 valores en
HEAD): es el formato probado. Este parche reescribe SOLO las líneas de las
claves que insertó la cirugía (las importa de sus módulos de textos) a
`Clave: "texto"`. Aborta sin tocar disco si el número de líneas convertidas
no es el esperado (otros agentes editan los .hjson a la vez).

  python3 tools/fix_hjson_comillas_v6189.py --check   (sólo cuenta)
  python3 tools/fix_hjson_comillas_v6189.py           (aplica)
"""
import json
import pathlib
import re
import sys

AQUI = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(AQUI))
from textos_voz_v6189 import VOZ  # noqa: E402
from textos_t6_v6189 import INQUIETUD  # noqa: E402

RAIZ = AQUI.parent / "AethonMod" / "Localization"
IDIOMAS = ["es-MX", "es-ES", "en-US"]
CHECK = "--check" in sys.argv

CLAVES = {f"{jefe}{n}" for jefe in VOZ for n in (1, 2, 3)}
CLAVES |= {"GuardianDetenido", "GuardianNivel", "LoreHabla19", "LoreSecVI", "LoreEpigrafe5",
           "LoreVI_P1", "LoreVI_P2", "LoreVI_P3"}
CLAVES |= {f"{vecino}{n + 1}" for vecino, variantes in INQUIETUD.items() for n in range(len(variantes["es-MX"]))}
ESPERADO = len(CLAVES)   # 18 voces + 2 guardián + 1 charla + 5 libro + 20 pueblo = 46
PATRON = re.compile(r"^([ \t]*)([A-Za-z0-9_]+): (?:''')(.*)(?:''')[ \t]*$")


def convertir(texto, idioma):
    salidas, n = [], 0
    for linea in texto.split("\n"):
        m = PATRON.match(linea)
        if m and m.group(2) in CLAVES:
            # El ''' interno ya se había sustituido por ' al escribir; no hay
            # escapes que deshacer: el texto entre los ''' es literal.
            salidas.append(f"{m.group(1)}{m.group(2)}: {json.dumps(m.group(3), ensure_ascii=False)}")
            n += 1
        else:
            salidas.append(linea)
    return "\n".join(salidas), n


def main():
    pendientes = []
    for idioma in IDIOMAS:
        ruta = RAIZ / f"{idioma}_Mods.AethonMod.hjson"
        nuevo, n = convertir(ruta.read_text(encoding="utf-8"), idioma)
        print(f"[parche] {idioma}: {n}/{ESPERADO} líneas '''…''' de una línea → cadenas JSON")
        if n != ESPERADO:
            print(f"[parche] ABORTA sin tocar disco — {idioma}: esperaba {ESPERADO}, hay {n} "
                  "(¿otro agento ya las convirtió, o cambió el formato?)")
            sys.exit(1)
        pendientes.append((ruta, nuevo))
    if CHECK:
        print("[parche] --check: nada escrito")
        return
    for ruta, texto in pendientes:
        ruta.write_text(texto, encoding="utf-8")
        print(f"[parche] escrito: {ruta.name}")
    print(f"[parche] LISTA: {len(pendientes)} archivos")


if __name__ == "__main__":
    main()
