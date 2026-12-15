#!/usr/bin/env python3
# paridad_localizacion_v6227.py — v6.227 — la paridad de localización con un
# analizador de HJSON de verdad (no con grep): es-ES y en-US deben tener las
# mismas claves, ninguna vacía, y cada clave que el código pide por su nombre
# literal («Mods.AethonMod.Algo.Clave») debe existir en los dos idiomas.
#
#   python3 tools/paridad_localizacion_v6227.py
#
# La ÚNICA asimetría tolerada es la lista MALETA de abajo: nombres de
# proyectiles que el código ya da en español y que es-ES deja comentados a
# propósito (la «maleta del fallback», ver la cabecera del es-ES), mientras
# en-US sí los traduce. Cualquier otra clave presente en un solo idioma es un
# FALLO; si una versión nueva añade otro nombre de esa clase, hay que añadirlo
# a la lista a sabiendas.
#
# Sale con 0 si no hay fallos y con 1 si hay alguno.
import glob
import os
import re
import sys

MALETA = {
    "Items.BoaEclipseProyectil.DisplayName",
    "Items.CicloEstelarProyectil.DisplayName",
    "Items.EclipsePrimordialProyectil.DisplayName",
    "Items.EstrellaMuertaProyectil.DisplayName",
    "Items.LluviaDeMeteorosProyectil.DisplayName",
    "Items.MareaGravitatoriaProyectil.DisplayName",
    "Items.MedusaNebularProyectil.DisplayName",
    "Items.OjoDivinoProyectil.DisplayName",
    "Items.PenduloDeJuicioProyectil.DisplayName",
    "Items.SinfoniaPrimordialProyectil.DisplayName",
    "Projectiles.MetronomoTardioProyectil.DisplayName",
}

# El analizador vive fuera del repositorio (pip --target); si no está, se
# avisa en vez de adivinar la estructura con expresiones regulares.
try:
    import hjson
except ImportError:
    for carpeta in ("/home/z/my-project/.work/pylibs",):
        if os.path.isdir(carpeta):
            sys.path.insert(0, carpeta)
    try:
        import hjson
    except ImportError:
        print(__doc__)
        print("FALTA el analizador: pip install --target /home/z/my-project/.work/pylibs hjson")
        sys.exit(2)

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "AethonMod")
IDIOMAS = ("es-ES", "en-US")


def ruta(idioma):
    return os.path.join(RAIZ, "Localization", f"{idioma}_Mods.AethonMod.hjson")


def claves_de(archivo):
    """El HJSON aplastado: {«Config.Clave.Label»: valor}."""
    with open(archivo, encoding="utf-8-sig") as f:
        datos = hjson.load(f)
    plano = {}

    def bajar(nodo, camino):
        if isinstance(nodo, dict):
            if not nodo:
                plano[camino] = ""
            for nombre, valor in nodo.items():
                bajar(valor, f"{camino}.{nombre}" if camino else nombre)
        else:
            plano[camino] = "" if nodo is None else str(nodo)

    bajar(datos, "")
    return plano


def claves_del_codigo():
    """Las claves «Mods.AethonMod.…» escritas literalmente en los .cs."""
    halladas = set()
    patron = re.compile(r"Mods\.AethonMod\.[A-Za-z0-9_]+(?:\.[A-Za-z0-9_]+)+")
    for cs in glob.glob(os.path.join(RAIZ, "**", "*.cs"), recursive=True):
        with open(cs, encoding="utf-8-sig") as f:
            for m in patron.finditer(f.read()):
                halladas.add(m.group(0)[len("Mods.AethonMod."):])
    return halladas


def main():
    fallos = 0
    actuales = {i: claves_de(ruta(i)) for i in IDIOMAS}
    print("claves: " + " · ".join(f"{i} {len(actuales[i])}" for i in IDIOMAS))

    solo_es = sorted(set(actuales["es-ES"]) - set(actuales["en-US"]))
    solo_en = sorted(set(actuales["en-US"]) - set(actuales["es-ES"]))
    for clave in solo_es:
        print(f"FALLO: la clave existe solo en es-ES: {clave}")
        fallos += 1
    for clave in solo_en:
        if clave in MALETA:
            print(f"tolerada (nombre propio de la maleta del fallback): solo en en-US: {clave}")
        else:
            print(f"FALLO: la clave existe solo en en-US: {clave}")
            fallos += 1

    # Una clave vacía en los dos idiomas a la vez es una elección de la casa
    # (un objeto sin texto de ayuda: «Tooltip: ""»); vacía en un solo idioma,
    # un texto que se le olvidó a la mitad de los jugadores.
    vacias_ambos = sorted(c for c, v in actuales["es-ES"].items()
                          if not v.strip() and not actuales["en-US"].get(c, "x").strip())
    print(f"claves vacías en los dos idiomas (sin texto de ayuda a propósito): {len(vacias_ambos)}")
    for idioma, otro in (("es-ES", "en-US"), ("en-US", "es-ES")):
        for clave, valor in sorted(actuales[idioma].items()):
            if not valor.strip() and actuales[otro].get(clave, "").strip():
                print(f"FALLO: la clave está vacía en {idioma} y tiene texto en {otro}: {clave}")
                fallos += 1

    # El código pide algunas claves completas y otras por su prefijo, pegando
    # el número al final («…Armas.DagaInvocada» + (t + 1)): la clave pedida
    # vale si existe tal cual o si hay claves que empiezan por ella.
    pedidas = claves_del_codigo()
    todas = set(actuales["es-ES"]) | set(actuales["en-US"])
    for clave in sorted(pedidas):
        for idioma in IDIOMAS:
            existentes = set(actuales[idioma])
            if not any(k == clave or k.startswith(clave) for k in existentes):
                print(f"FALLO: el código pide una clave que no existe en {idioma}: {clave}")
                fallos += 1

    resueltas = sorted(c for c in pedidas
                       if any(k == c or k.startswith(c) for k in actuales["es-ES"])
                       and any(k == c or k.startswith(c) for k in actuales["en-US"]))
    print(f"claves pedidas por su nombre literal en el código: {len(pedidas)} · presentes en los dos idiomas: {len(resueltas)}")
    print(f"FALLOS: {fallos}")
    return 0 if fallos == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
