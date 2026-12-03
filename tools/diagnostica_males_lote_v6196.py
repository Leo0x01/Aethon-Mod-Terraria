#!/usr/bin/env python3
"""diagnostica_males_lote_v6196.py — T5b: para cada PreDraw que el barrido
marca MAL, imprime SU traza de fallo (el camino de lote hasta el contrato
roto) para separar los BUGS reales (catch que cierra tras reabrir) de los
falsos positivos del registro (llamadas con semántica sin modelar)."""

import re
import subprocess
import sys

RAIZ = "AethonMod/"

# los 14 MAL del barrido (ruta, clase)
MALES = [
    ("Content/Projectiles/Jefes/AtaqueFusionProjectile.cs", "AtaqueFusionProjectile"),
    ("Content/Projectiles/Definitivas/DevoracionEterna.cs", "DevoracionEterna"),
    ("Content/NPCs/DummyNegroNPC.cs", "DummyNegroNPC"),
    ("Content/NPCs/ElCronista.cs", "ElCronista"),
    ("Content/Projectiles/Cosmetic/EscupidizoProjectile.cs", "EscupidizoProjectile"),
    ("Content/Projectiles/Jefes/JefeHacesProjectiles.cs", "JefeRC2Proj"),
    ("Content/Projectiles/LlegadaBrumaProjectile.cs", "LlegadaBrumaProjectile"),
    ("Content/Projectiles/V20/PlasmaStormProjectile.cs", "PlasmaStormProjectile"),
    ("Content/Projectiles/V20/QuantumSplitProjectile.cs", "QuantumSplitProjectile"),
    ("Content/Projectiles/Jefes/RayoConcentradoDelDiosProjectile.cs", "RayoConcentradoDelDiosProjectile"),
    ("Content/NPCs/AethonSellado.cs", "RayoSolarSelladoProjectile"),
    ("Content/Weapons/Definitivas/RenglonFinal.cs", "RenglonCargaProj"),
    ("Content/Weapons/Definitivas/TajoDelVacio.cs", "TajoDelVacioProj"),
    ("Content/Globals/TestAdvancedFX.cs", "TestAdvancedFX"),
]

for ruta, clase in MALES:
    r = subprocess.run(
        [sys.executable, "-I", "tools/audit_lote_v6195.py",
         "--cs", RAIZ + ruta, "--clase", clase, "--metodo", "PreDraw",
         "--entrada", "abierto", "--salida", "abierto", "--traza"],
        capture_output=True, text=True, timeout=300)
    trazas = [l.strip() for l in r.stdout.splitlines() if "traza:" in l]
    fallos = [l.strip() for l in r.stdout.splitlines() if "· " in l and ("MAL" in l or "Sin lote" in l or "YA abierto" in l or "CERRADO" in l)]
    print(f"== {clase} ({ruta})")
    for f in fallos[:3]:
        print(f"   {f[:170]}")
    for t in trazas[:2]:
        print(f"   {t[:400]}")
    print()
