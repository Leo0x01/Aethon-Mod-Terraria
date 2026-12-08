#!/usr/bin/env python3
# compara_banco_v6215.py — ¿la montura «Andar Estelar» vuela IGUAL que la
# escoba de bruja? La comparación TICK A TICK de las dos trazas del banco
# de vuelo (arnes/salida/v6215_banco_*_informe.txt): por cada fase, la
# diferencia máxima de vX/vY/dx/dy y el PRIMER TICK que divergen; y el
# veredicto global con el umbral de la casa (0,05 px/t: el redondeo del
# juego dibuja a 1/16 px, así que 0,05 es «idéntico en la pantalla»).
import sys

def leer_traza(ruta):
    """Devuelve {tick: (fase, estado, vX, vY, dx, dy)} de la sección «la traza»."""
    traza, dentro = {}, False
    for linea in open(ruta, encoding="utf-8"):
        if "la traza (un renglón por tick" in linea:
            dentro = True
            continue
        if dentro:
            if linea.startswith("── las lecturas"):
                break
            partes = linea.split()
            if len(partes) >= 10:
                t = int(partes[0])
                traza[t] = (int(partes[1]), int(partes[2]),
                            float(partes[3]), float(partes[4]),
                            float(partes[5]), float(partes[6]),
                            float(partes[9]), float(partes[10]))
    return traza

escoba = leer_traza("/home/z/my-project/arnes/salida/v6215_banco_escoba_informe.txt")
mod = leer_traza("/home/z/my-project/arnes/salida/v6215_banco_mod_informe.txt")
ticks = sorted(set(escoba) & set(mod))
print("traza de la escoba: %d ticks · traza del mod: %d ticks · comunes: %d"
      % (len(escoba), len(mod), len(ticks)))
if not ticks:
    sys.exit("NO HAY TICKS COMUNES QUE COMPARAR")

UMBRAL = 0.05
peor = {"vX": 0.0, "vY": 0.0, "dx": 0.0, "dy": 0.0}
primer = None
por_fase = {}
for t in ticks:
    e, m = escoba[t], mod[t]
    dif = {
        "estado": 0 if e[1] == m[1] else 1,
        "vX": abs(e[2] - m[2]),
        "vY": abs(e[3] - m[3]),
        "dx": abs(e[4] - m[4]),
        "dy": abs(e[5] - m[5]),
    }
    fase = e[0]
    if fase not in por_fase:
        por_fase[fase] = {"vX": 0.0, "vY": 0.0, "dx": 0.0, "dy": 0.0,
                          "estado_distinto": 0, "primer": None}
    f = por_fase[fase]
    for k in ("vX", "vY", "dx", "dy"):
        if dif[k] > f[k]:
            f[k] = dif[k]
        if dif[k] > peor[k]:
            peor[k] = dif[k]
    if dif["estado"]:
        f["estado_distinto"] += 1
    malo = dif["estado"] or max(dif[k] for k in ("vX", "vY", "dx", "dy")) > UMBRAL
    if malo and primer is None:
        primer = (t, fase, e, m)
    if malo and f["primer"] is None:
        f["primer"] = t

print()
print("por fase (diferencia MÁXIMA entre escoba y montura del mod):")
for fase in sorted(por_fase):
    f = por_fase[fase]
    marca = "  ¡DIVIERTE!" if (f["estado_distinto"] or max(f[k] for k in ("vX", "vY", "dx", "dy")) > UMBRAL) else ""
    print("  fase %2d: vX %.3f · vY %.3f · dx %.2f · dy %.2f · estados distintos %d%s"
          % (fase, f["vX"], f["vY"], f["dx"], f["dy"], f["estado_distinto"], marca))
print()
print("lo PEOR de toda la corrida: vX %.3f · vY %.3f · dx %.2f · dy %.2f (umbral %.2f)"
      % (peor["vX"], peor["vY"], peor["dx"], peor["dy"], UMBRAL))
if primer:
    t, fase, e, m = primer
    print("PRIMER TICK QUE DIVERGE: t=%d (fase %d) · escoba estado=%d v=(%.3f,%.3f) pos=(%.1f,%.1f) · mod estado=%d v=(%.3f,%.3f) pos=(%.1f,%.1f)"
          % (t, fase, e[1], e[2], e[3], e[4], e[5], m[1], m[2], m[3], m[4], m[5]))
    sys.exit(1)
print("VEREDICTO: la montura vuela IGUAL que la escoba en los %d ticks comunes (diferencias ≤ %.2f)"
      % (len(ticks), UMBRAL))
