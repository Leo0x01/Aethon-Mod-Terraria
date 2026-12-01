#!/usr/bin/env python3
# fix_try_finally_v6189.py — SELLADOARSENAL: C# exige catch/finally tras un
# try. El patrón de lote «AbrirAdditive(); try { ... } CerrarLoteSiAbierto();»
# queda «try { ... } finally { CerrarLoteSiAbierto(); }» — el lote SIEMPRE se
# cierra, incluso en excepción (la regla de la casa R21/R49).
import re, sys

RUTA = "/home/z/my-project/mod/AethonMod/Content/Projectiles/Jefes/SelladoArsenalProjectiles.cs"

with open(RUTA, encoding="utf-8") as f:
    lineas = f.readlines()

def es_comentario(s):
    return s.lstrip().startswith("//")

def cuenta_llaves(s):
    # solo se cuentan en líneas de código (los comentarios citan «catch { }»)
    if es_comentario(s):
        return 0
    return s.count("{") - s.count("}")

cambios = 0
i = 0
while i < len(lineas):
    if lineas[i].strip() == "try":
        # el bloque abre en la línea siguiente
        if i + 1 < len(lineas) and lineas[i + 1].strip() == "{":
            profundidad = 0
            j = i + 1
            while j < len(lineas):
                profundidad += cuenta_llaves(lineas[j])
                if profundidad == 0:
                    break
                j += 1
            # j = llave que CIERRRA el try; busca la siguiente instrucción
            k = j + 1
            while k < len(lineas) and lineas[k].strip() == "":
                k += 1
            if k < len(lineas) and lineas[k].strip() == "VFXCore.CerrarLoteSiAbierto();":
                sangria = re.match(r"\s*", lineas[k]).group(0)
                lineas[k] = sangria + "finally { VFXCore.CerrarLoteSiAbierto(); }\n"
                cambios += 1
            i = k
    i += 1

with open(RUTA, "w", encoding="utf-8") as f:
    f.writelines(lineas)

print(f"[fix] try→finally aplicados: {cambios}")
