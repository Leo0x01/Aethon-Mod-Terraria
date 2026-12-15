#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""renombra_cubo_solar_v6231.py — EL METRÓNOMO SE VUELVE CUBO SOLAR.

LA CARTA: «copia todo el cubo en una nueva arma llamada Cubo Solar y borra
todo lo referente al metrónomo […] el Cubo Solar debe ser igual que el
metrono pero sin el nombre y lo mismo va para todos los recursos y codigos
que tenga dentro y fueron usados».

Este script hace EL RENOMBRADO MECÁNICO (los comentarios que cuentan
historia se retocan a mano después):

  · los archivos: los cuatro .cs del arma, los cinco sonidos, el marco,
    el icono del arma; el espacio y las estrellas pasan a nombres
    COMPARTIDOS por las tres figuras (EspacioDeLasFiguras,
    EstrellasDeLasFiguras).
  · los nombres, en orden de lo más específico a lo más general.
  · el arnés: el banco metronomo224 pasa a cubosolar224 y la sonda lee al
    Cubo Solar.

Los documentos históricos (CHANGES e INFORMES de versiones pasadas) quedan
como están: son el registro de lo que pasó; el ARMA no lleva ni su nombre.
"""

import subprocess
from pathlib import Path

RAIZ = Path(".")


def git_mv(desde, hacia):
    r = subprocess.run(["git", "mv", str(desde), str(hacia)], capture_output=True, text=True)
    if r.returncode != 0:
        print(f"[!] git mv {desde}: {r.stderr.strip()[:90]}")
    else:
        print(f"[mv] {desde} → {hacia}")


# ── 1) LOS ARCHIVOS ───────────────────────────────────────────────────────
P = "AethonMod/Content/Projectiles/Libreria"
W = "AethonMod/Content/Weapons/Libreria"
S = "AethonMod/Content/Sounds"

git_mv(f"{P}/MetronomoTardioProyectil.cs", f"{P}/CuboSolarProyectil.cs")
git_mv(f"{P}/GeometriaDelCuboTardio.cs", f"{P}/GeometriaDelCuboSolar.cs")
git_mv(f"{P}/RenderizadorDelCuboTardio.cs", f"{P}/PintorDelCuboSolar.cs")
git_mv("AethonMod/Content/Systems/SondaDelCuboTardio.cs", "AethonMod/Content/Systems/SondaDelCuboSolar.cs")
for momento in ["Uso", "Golpe", "Cierre", "Enciende", "Estalla"]:
    git_mv(f"{S}/MetronomoTardio_{momento}.wav", f"{S}/CuboSolar_{momento}.wav")
git_mv("AethonMod/Content/Dusts/PolvoChispaTardia.png", "AethonMod/Content/Dusts/PolvoChispaSolar.png")
git_mv("tools/gen_sonidos_metronomo_v6229.py", "tools/gen_sonidos_cubo_v6229.py")
git_mv(f"{P}/EspacioTardio.png", f"{P}/EspacioDeLasFiguras.png")
git_mv(f"{P}/EstrellasTardias.png", f"{P}/EstrellasDeLasFiguras.png")
git_mv(f"{P}/MarcoTardio.png", f"{P}/MarcoDelCuboSolar.png")
git_mv(f"{W}/MetronomoTardio.png", f"{W}/CuboSolar.png")

# ── 2) LOS NOMBRES (lo más específico primero) ────────────────────────────
# EL METRÓNOMO DE PÚLSAR es OTRA arma del mod (la apuesta 1): se protege
# entera mientras el Cubo Solar toma su nombre nuevo.
PROTEGIDOS = [
    "MetronomoPulsar", "AureolaMetronomoPulsar", "Metrónomo de Púlsar",
    "METRÓNOMO DE PÚLSAR", "metrónomo de púlsar", "Pulsar Metronome",
    "Pulsar metronome", "Metronome Pulse", "Pulso del Metrónomo",
]

REEMPLAZOS = [
    ("PolvoChispaTardia", "PolvoChispaSolar"),
    ("CHISPA TARDÍA", "CHISPA SOLAR"),
    ("chispa tardía", "chispa solar"),
    # clases y tipos
    ("MetronomoTardioProyectil", "CuboSolarProyectil"),
    ("MetronomoTardio", "CuboSolar"),
    ("GeometriaDelCuboTardio", "GeometriaDelCuboSolar"),
    ("RenderizadorDelCuboTardio", "PintorDelCuboSolar"),
    ("SondaDelCuboTardio", "SondaDelCuboSolar"),
    ("PosturaDelCuboTardio", "PosturaDelCuboSolar"),
    ("EscenaDelCuboTardio", "EscenaDelCuboSolar"),
    ("TexturasDelCuboTardio", "TexturasDelCuboSolar"),
    ("MallaDelSol", "EsferaDelSolVieja"),      # muere con el sol rúnico (paso aparte)
    ("CuboTardio", "CuboSolar"),
    # los recursos compartidos por las tres figuras
    ("EspacioTardio", "EspacioDeLasFiguras"),
    ("EstrellasTardias", "EstrellasDeLasFiguras"),
    ("MarcoTardio", "MarcoDelCuboSolar"),
    # el arnés: el banco y su modo
    ("METRONOMO224", "CUBOSOLAR224"),
    ("metronomo224", "cubosolar224"),
    ("Metronomo224", "Cubosolar224"),
    # el nombre público y su historia (es)
    ("Metrónomo Tardío", "Cubo Solar"),
    ("METRÓNOMO TARDÍO", "CUBO SOLAR"),
    ("el Metrónomo", "el Cubo Solar"),
    ("El Metrónomo", "El Cubo Solar"),
    ("del Metrónomo", "del Cubo Solar"),
    ("Metrónomo", "Cubo Solar"),
    ("metrónomo", "cubo solar"),
    # inglés
    ("Tardy Metronome Sphere", "Solar Cube Sphere"),
    ("Tardy Metronome", "Solar Cube"),
    ("Tardy metronome", "solar cube"),
    ("tardy metronome", "solar cube"),
    ("Metronome", "Solar Cube"),
    ("metronome", "solar cube"),
]

CARPETAS = [
    "AethonMod/Content",
    "AethonMod/Localization",
    "tools/arnes_v6224",
    "tools/gen_dodecaedro_v6230.py",
    "tools/gen_sonidos_dodecaedro_v6230.py",
    "PROMPT-PROXIMA-SESION.md",
]

tocados = 0
for carpeta in CARPETAS:
    base = Path(carpeta)
    archivos = [base] if base.is_file() else sorted(base.rglob("*.cs"))
    archivos += sorted(base.rglob("*.hjson")) if base.is_dir() else []
    if base.is_file() and base.suffix == ".py":
        archivos = [base]
    for archivo in archivos:
        if "obj/" in str(archivo) or "_informe" in archivo.name:
            continue
        texto = archivo.read_text(encoding="utf-8")
        nuevo = texto
        for i, frase in enumerate(PROTEGIDOS):
            nuevo = nuevo.replace(frase, f"\x01{i}\x01")
        for viejo, hacia in REEMPLAZOS:
            nuevo = nuevo.replace(viejo, hacia)
        for i, frase in enumerate(PROTEGIDOS):
            nuevo = nuevo.replace(f"\x01{i}\x01", frase)
        if nuevo != texto:
            archivo.write_text(nuevo, encoding="utf-8")
            tocados += 1
            print(f"[ed] {archivo}")

print(f"\n{tocados} archivos renombrados por dentro")

# ── 3) LO QUE QUEDA POR AHÍ (para el repaso a mano) ────────────────────────
print("\n=== las menciones que quedan (para retocar a mano) ===")
r = subprocess.run(
    ["grep", "-rn", "-i", "metron\|tard", "AethonMod/Content", "AethonMod/Localization",
     "tools/arnes_v6224/Sistema.cs", "tools/arnes_v6224/V6224b.cs", "tools/arnes_v6224/V6225.cs",
     "tools/arnes_v6224/V6227.cs", "tools/arnes_v6224/V6222.cs", "tools/arnes_v6224/V6230.cs",
     "tools/arnes_v6224/V6221.cs", "--include=*.cs", "--include=*.hjson"],
    capture_output=True, text=True)
lineas = [l for l in r.stdout.splitlines() if "obj/" not in l]
for l in lineas[:40]:
    print(l[:150])
print(f"... {len(lineas)} líneas en total")
