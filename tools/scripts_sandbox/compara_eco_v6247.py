#!/usr/bin/env python3
# compara_eco_v6247.py — compara el bloque Eco de los dos archivos de localización
# (cuántas claves del inglés son en realidad el mismo texto en español).
import re, sys

RUTA = "/home/z/my-project/Aethon-Mod-Terraria/AethonMod/Localization/"


def bloque(archivo):
    lineas = open(archivo, encoding="utf-8").read().split("\n")
    dentro, prof, tabla = False, 0, {}
    for ln in lineas:
        if not dentro:
            if ln.rstrip() == "Eco: {":
                dentro, prof = True, 0
            continue
        if ln.startswith("\t") and not ln.startswith("\t\t") and ln.rstrip() == "\t}":
            break
        m = re.match(r"^\t([A-Za-z0-9_]+): (.*)$", ln)
        if m:
            tabla[m.group(1)] = m.group(2).strip().strip('"')
            continue
        m = re.match(r"^\t([A-Za-z0-9_]+): \{$", ln)
        if m:
            continue
        m = re.match(r"^\t\t([A-Za-z0-9_]+): (.*)$", ln)
        if m:
            tabla[m.group(2) and "" or m.group(1)] = m.group(2).strip().strip('"')
    return tabla


es = bloque(RUTA + "es-ES_Mods.AethonMod.hjson")
en = bloque(RUTA + "en-US_Mods.AethonMod.hjson")
iguales = sum(1 for k in es if k in en and es[k] == en[k])
palabras_es = sum(1 for k in en if re.search(r"\b(el|la|los|las|grimorio|de|que|con)\b", en[k], re.I))
print("claves es", len(es), "· en", len(en), "· con el MISMO texto", iguales,
      "· con palabras españolas en en-US", palabras_es)
print("ejemplo en-US LunaDeSangre-like:", en.get("KingSlime1", "")[:70])
print("total de líneas del bloque Eco en en-US que empiezan por «El grimorio» o «La »:",
      sum(1 for v in en.values() if v.startswith(("El grimorio", "La ", "El "))))
