#!/usr/bin/env python3
# lee_api_v6203.py — lee UNA respuesta de la API de GitHub (guardada en un archivo)
# e imprime solo lo que se pide. Sale con 1 si la respuesta es un error.
# Uso: python3 -I lee_api_v6203.py <archivo.json> <release|asset|estado> [md5 tamaño nombre_asset]
import json
import sys

ruta, modo = sys.argv[1], sys.argv[2]
try:
    d = json.load(open(ruta, encoding="utf-8"))
except Exception as e:                                  # la respuesta no es UN JSON válido
    print("ERROR:respuesta ilegible (%s)" % e)
    sys.exit(1)


def fallo(mensaje):
    errores = [x.get("message") for x in (d.get("errors") or []) if isinstance(x, dict)]
    print("ERROR:" + str(mensaje) + (" " + str(errores) if errores else ""))
    sys.exit(1)


if not isinstance(d, dict):
    fallo("la respuesta no es un objeto")
if modo == "release":
    # lo que debe cumplir el release ya creado o recién nacido
    if "id" not in d:
        fallo(d.get("message"))
    if d.get("tag_name") != "v6.217":
        fallo("el release no es del tag v6.217 sino " + str(d.get("tag_name")))
    if d.get("draft"):
        fallo("el release está en borrador")
    print(d["id"])
elif modo == "asset":
    if "browser_download_url" not in d:
        fallo(d.get("message"))
    print(d["browser_download_url"])
elif modo == "estado":
    md5, tamaño, nombre = sys.argv[3], int(sys.argv[4]), sys.argv[5]
    if "id" not in d:
        fallo(d.get("message"))
    activos = d.get("assets") or []
    print("    release: %s · draft: %s · prerelease: %s · publicado: %s" % (
        d.get("name"), d.get("draft"), d.get("prerelease"), d.get("published_at")))
    print("    página: " + str(d.get("html_url")))
    print("    cuerpo: %d caracteres · trae el md5 %s: %s" % (len(d.get("body") or ""), md5, md5 in (d.get("body") or "")))
    print("    assets: %s" % [(a.get("name"), a.get("size"), a.get("state")) for a in activos])
    bueno = (not d.get("draft")) and len(activos) == 1 and activos[0].get("name") == nombre and activos[0].get("size") == tamaño
    sys.exit(0 if bueno else 1)
else:
    print("ERROR:modo desconocido " + modo)
    sys.exit(1)
