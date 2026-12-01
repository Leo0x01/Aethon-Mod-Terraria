#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""completar_displaynames_v6189.py — LOS 19 DISPLAYNAME PERDIDOS (v6.189).

EL LOOP cazó la regresión: los DisplayName de los proyectiles NUEVOS de la
v6.189 (el arsenal del Sellado, el Sol Coronado, la nova y la zona de la
Gigante) se escribieron SOLO en EN — ES y MX quedaron sin ellos y el gate
«claves EN sin texto ES» subió de 185 (el histórico publicado) a 204.

LA CURA: insertar los 19 en es-ES y es-MX, dentro del bloque Projectiles
de cada hjson (con su traducción natural, no la copia del inglés)."""
import pathlib
import re
import sys

RAIZ = pathlib.Path("/home/z/my-project/mod/AethonMod/Localization")

# Los 19 DisplayName nuevos de la v6.189 (clave → español)
NOMBRES = {
    "SolCoronadoNovaProjectile": "Nova del Sol Coronado",
    "SolCoronadoProjectile": "Sol Coronado",
    "BrumaNovaGiganteProjectile": "Nova de Bruma de la Gigante",
    "ZonaEstallidoGiganteProjectile": "Zona de Estallido de la Gigante",
    "AnilloPruebasSelladoProjectile": "Anillo de Pruebas del Sellado",
    "ChispaSelladaProjectile": "Chispa Sellada",
    "ColumnaNebularSelladoProjectile": "Columna Nebular del Sellado",
    "CometaEclipseSelladoProjectile": "Cometa del Eclipse Sellado",
    "DimensionNegraSelladaProjectile": "Dimensión Negra Sellada",
    "EstrellaHijaSelladaProjectile": "Estrella Hija Sellada",
    "GiganteEsclavaSelladaProjectile": "Gigante Esclava Sellada",
    "MiradaSelladaProjectile": "Mirada Sellada",
    "OchoSelladoProjectile": "Ojo Ocho Sellado",
    "PaginaArrancadaSelladaProjectile": "Página Arrancada del Sellado",
    "RunaSpiralSelladaProjectile": "Runa en Espiral Sellada",
    "SelloInvertidoSelladoProjectile": "Sello Invertido Sellado",
    "SolNebularSelladoProjectile": "Sol Nebular Sellado",
    "TelegrafoSelladoProjectile": "Telégrafo Sellado",
    "TormentaSolarSelladoProjectile": "Tormenta Solar del Sellado",
}

BLOQUE = (
    "\n"
    + "\n".join(
        f"\t{clase}: {{\n\t\tDisplayName: {texto}\n\t}}"
        for clase, texto in NOMBRES.items()
    )
)


def insertar(archivo: pathlib.Path) -> bool:
    lineas = archivo.read_text(encoding="utf-8").splitlines(keepends=True)
    # el cierre del bloque «Projectiles: {» = la primera línea «}» tras su apertura
    inicio = next((i for i, l in enumerate(lineas) if re.match(r"^Projectiles:\s*\{", l)), None)
    if inicio is None:
        print(f"[{archivo.name}] SIN bloque Projectiples — no se toca")
        return False
    cierre = next((i for i in range(inicio + 1, len(lineas)) if lineas[i].startswith("}")), None)
    if cierre is None:
        print(f"[{archivo.name}] bloque Projectiles SIN cierre — no se toca")
        return False
    cuerpo = "".join(lineas[inicio + 1 : cierre])
    faltan = [c for c in NOMBRES if not re.search(rf"^\s*{c}:\s*\{{", cuerpo, re.M)]
    if not faltan:
        print(f"[{archivo.name}] ya están los 19 — nada que hacer")
        return False
    bloque_nuevo = "\n".join(
        f"\t{c}: {{\n\t\tDisplayName: {NOMBRES[c]}\n\t}}" for c in faltan
    )
    # se injerta ANTES del cierre del bloque, con el estilo de sangría del archivo
    lineas[cierre:cierre] = [bloque_nuevo + "\n"]
    archivo.write_text("".join(lineas), encoding="utf-8")
    print(f"[{archivo.name}] añadidos {len(faltan)} DisplayName")
    return True


def main() -> int:
    for idioma in ("es-ES", "es-MX"):
        insertar(RAIZ / f"{idioma}_Mods.AethonMod.hjson")
    # verificación: EN-sin-ES vuelve a 185
    import hjson

    def aplanar(obj, pref=""):
        cs = {}
        for k, v in obj.items():
            kk = f"{pref}.{k}" if pref else k
            cs.update(aplanar(v, kk)) if isinstance(v, dict) else cs.update({kk: v})
        return cs

    es = aplanar(hjson.loads((RAIZ / "es-ES_Mods.AethonMod.hjson").read_text(encoding="utf-8")))
    en = aplanar(hjson.loads((RAIZ / "en-US_Mods.AethonMod.hjson").read_text(encoding="utf-8")))
    mx = aplanar(hjson.loads((RAIZ / "es-MX_Mods.AethonMod.hjson").read_text(encoding="utf-8")))
    faltan_es = sum(1 for k in en if k not in es)
    faltan_mx = sum(1 for k in en if k not in mx)
    print(f"verificación: EN-sin-ES={faltan_es} · EN-sin-MX={faltan_mx} (objetivo: 185/185)")
    return 0 if faltan_es == 185 else 1


if __name__ == "__main__":
    sys.exit(main())
