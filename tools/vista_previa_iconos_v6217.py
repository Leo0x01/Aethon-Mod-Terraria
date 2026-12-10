#!/usr/bin/env python3
"""vista_previa_iconos_v6217.py — amplía ×8 (vecino más cercano) los iconos de
buff viejos (git HEAD) y nuevos para mirarlos. Sale a /tmp/render/iconos/."""
import io
import pathlib
import subprocess

from PIL import Image

REPO = pathlib.Path("/home/z/my-project/mod/Aethon-Mod-Terraria")
SAL = pathlib.Path("/tmp/render/iconos")
SAL.mkdir(parents=True, exist_ok=True)
RUTAS = ["AethonMod/Content/Mounts/AndarEstelarBuff.png",
         "AethonMod/Content/Buffs/JuicioDelAlba.png",
         "AethonMod/Content/Buffs/VastagoDelEternoBuff.png",
         "AethonMod/Content/Buffs/AuraVacioBuff.png"]   # referencia estándar 32x32
FONDO = (38, 30, 52, 255)   # un fondo oscuro neutro, como la barra de buffs

for r in RUTAS:
    nombre = pathlib.Path(r).stem
    nuevo = Image.open(REPO / r).convert("RGBA")
    viejo_bytes = subprocess.run(["git", "-C", str(REPO), "show", "HEAD:" + r], capture_output=True, check=True).stdout
    viejo = Image.open(io.BytesIO(viejo_bytes)).convert("RGBA")
    print("%-24s viejo %s · nuevo %s" % (nombre, viejo.size, nuevo.size))
    for et, im in (("viejo", viejo), ("nuevo", nuevo)):
        lieno = Image.new("RGBA", (32, 32), FONDO)
        lieno.alpha_composite(im, (0, 0))
        lieno.resize((256, 256), Image.NEAREST).convert("RGB").save(SAL / ("%s_%s.png" % (nombre, et)))
print("previews:", sorted(p.name for p in SAL.iterdir()))
