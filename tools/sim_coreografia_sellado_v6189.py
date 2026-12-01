#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
sim_coreografia_sellado_v6189 — EL ESPEJO de ElegirAtaque (v6.189).

La letra del dueño: «regenera la coreografia para el jefe de Aethon
Sellado usando ahora todo el arcenal que tiene el grimorio…» — y la casa
exige que la MISMA lógica que corre en el NPC corra AQUÍ: el .cs se LEE
(enum AtaqueSellado + tabla PESOS, por regex) y elegir_ataque() replica
AethonSellado.ElegirAtaque línea por línea (mismos recortes, mismas
cerraduras de emergencia).

10.000 selecciones por fase:
  · cada ataque permitido aparece (peso > 0),
  · ningún ataque se repite consecutivo,
  · los de fase >= 2 (peso 0 en fase 1) no salen en fase 1,
  · tabla de frecuencias por fase.

Veredicto final: «VEREDICTO COREOGRAFÍA: ✔» (o el grito del fallo).
"""
import random
import re
import sys
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent
CS = RAIZ / "AethonMod" / "Content" / "NPCs" / "AethonSellado.cs"

N_SELECCIONES = 10_000
SEMILLA = 6189          # reproducible: el veredicto no tira dados

# EL CONTRATO de la tarea: 15 filas x fases 1/2/3, orden del enum menos
# Ninguno (Gigante 16/12/10 · … · Teletransporte 6/5/4).
ESPEC = [
    ("GiganteEsclava", 16, 12, 10),
    ("EstrellaHija", 16, 12, 10),
    ("TormentaSolar", 14, 12, 10),
    ("AnilloPruebas", 14, 8, 6),
    ("Mirada", 14, 10, 10),
    ("LluviaChispas", 12, 10, 8),
    ("DimensionNegra", 0, 10, 10),
    ("CometaEclipse", 0, 12, 12),
    ("OchoSellado", 0, 12, 12),
    ("SelloInvertido", 0, 10, 12),
    ("PaginaArrancada", 0, 12, 14),
    ("CoroDeLosOnce", 0, 10, 10),
    ("RuedaSolar", 10, 8, 8),
    ("LaPareja", 12, 8, 6),
    ("Teletransporte", 6, 5, 4),
]


def leer_enum(texto):
    """El enum AtaqueSellado del .cs, en orden (sin comentarios)."""
    m = re.search(r"enum\s+AtaqueSellado\s*:\s*byte\s*\{(.*?)\n\s*\}", texto, re.S)
    if not m:
        raise SystemExit("GRITO: no encontré el enum AtaqueSellado en el .cs")
    cuerpo = re.sub(r"//[^\n]*", "", m.group(1))
    nombres = []
    for tok in cuerpo.split(","):
        tok = tok.strip()
        if not tok:
            continue
        nombres.append(tok.split("=")[0].strip())
    return nombres


def leer_pesos(texto):
    """La tabla PESOS del .cs, fila por fila (sin comentarios)."""
    m = re.search(r"PESOS\s*=\s*new\s*float\[,\]\s*\{(.*?)\n\s*\};", texto, re.S)
    if not m:
        raise SystemExit("GRITO: no encontré la tabla PESOS en el .cs")
    cuerpo = re.sub(r"//[^\n]*", "", m.group(1))
    filas = re.findall(
        r"\{\s*([0-9.]+)f?\s*,\s*([0-9.]+)f?\s*,\s*([0-9.]+)f?\s*\}", cuerpo)
    if not filas:
        raise SystemExit("GRITO: la tabla PESOS no tiene filas legibles")
    return [[float(a), float(b), float(c)] for a, b, c in filas]


def elegir_ataque(fase, ultimo, dado, nombres, pesos):
    """ESPEJO EXACTO de AethonSellado.ElegirAtaque: pesos por fase,
    EXCLUYE el último, normaliza y tira el dado."""
    col = min(max(fase, 1), 3) - 1          # MathHelper.Clamp(fase, 1, 3) - 1
    tirada = min(max(dado, 0.0), 0.999999)  # el dado vive en [0,1)
    filas = len(pesos)
    total = 0.0
    for i in range(1, filas + 1):
        if nombres[i] != ultimo:
            total += pesos[i - 1][col]
    if total <= 0.0:                        # la cerradura de emergencia
        for i in range(1, filas + 1):
            if nombres[i] != ultimo and pesos[i - 1][col] > 0.0:
                return nombres[i]
        return nombres[1]                   # GiganteEsclava
    tirada *= total
    acumulado = 0.0
    for i in range(1, filas + 1):
        if nombres[i] == ultimo:
            continue
        acumulado += pesos[i - 1][col]
        if tirada < acumulado:
            return nombres[i]
    return nombres[1]                       # la deriva del float


def main():
    texto = CS.read_text(encoding="utf-8")
    nombres = leer_enum(texto)
    pesos = leer_pesos(texto)
    fallos = []

    print("== EL ESPEJO DE LA COREOGRAFÍA (v6.189) ==")
    print(f".cs leído: {CS}")
    print(f"enum AtaqueSellado: {len(nombres)} miembros "
          f"({nombres[0]}, {nombres[1]}, …, {nombres[-1]})")
    print(f"tabla PESOS: {len(pesos)} filas × {len(pesos[0])} fases")

    # 1) EL ORDEN DEL ENUM contra el contrato
    esperado = ["Ninguno"] + [n for n, *_ in ESPEC]
    if nombres != esperado:
        fallos.append(f"el enum no coincide con el contrato:\n"
                      f"    {nombres}\n    {esperado}")

    # 2) LA TABLA contra el contrato (orden = enum menos Ninguno)
    if len(pesos) != len(ESPEC):
        fallos.append(f"PESOS tiene {len(pesos)} filas, el contrato pide {len(ESPEC)}")
    else:
        for (nombre, a, b, c), fila in zip(ESPEC, pesos):
            if [float(a), float(b), float(c)] != fila:
                fallos.append(f"pesos de {nombre}: {fila} != contrato "
                              f"{[float(a), float(b), float(c)]}")

    rng = random.Random(SEMILLA)

    for fase in (1, 2, 3):
        col = fase - 1
        permitidos = [nombres[i + 1] for i in range(len(pesos)) if pesos[i][col] > 0]
        vetados = [nombres[i + 1] for i in range(len(pesos)) if pesos[i][col] <= 0]
        peso_de = {nombres[i + 1]: pesos[i][col] for i in range(len(pesos))}

        cuenta = {n: 0 for n in nombres[1:]}
        repetido = 0
        vetado_visto = []
        ultimo = "Ninguno"
        for _ in range(N_SELECCIONES):
            eleccion = elegir_ataque(fase, ultimo, rng.random(), nombres, pesos)
            if eleccion == ultimo and ultimo != "Ninguno":
                repetido += 1
            if eleccion in vetados:
                vetado_visto.append(eleccion)
            cuenta[eleccion] += 1
            ultimo = eleccion

        print(f"\n== FASE {fase} — {N_SELECCIONES} selecciones ==")
        for n in nombres[1:]:
            marca = "" if peso_de[n] > 0 else "  (peso 0)"
            print(f"  {n:<16} {cuenta[n]:>6}  ({100.0 * cuenta[n] / N_SELECCIONES:5.2f} %){marca}")

        if repetido:
            fallos.append(f"fase {fase}: {repetido} repeticiones consecutivas")
        if vetado_visto:
            fallos.append(f"fase {fase}: salieron ataques vetados "
                          f"{sorted(set(vetado_visto))}")
        faltantes = [n for n in permitidos if cuenta[n] == 0]
        if faltantes:
            fallos.append(f"fase {fase}: ataques permitidos que NUNCA salieron: {faltantes}")

        if fase == 1:
            # los de fase >= 2 no salen en fase 1
            f2 = [n for n, a, b, c in ESPEC if a == 0]
            colados = [n for n in f2 if cuenta[n] > 0]
            if colados:
                fallos.append(f"fase 1: ataques de fase >= 2 colados: {colados}")
            else:
                print(f"  fase 1 limpia: ninguno de {f2} asomó")

    print()
    if fallos:
        print("GRITO DE LA COREOGRAFÍA:")
        for f in fallos:
            print(f"  ✘ {f}")
        print("VEREDICTO COREOGRAFÍA: ✘")
        return 1
    print("VEREDICTO COREOGRAFÍA: ✔")
    return 0


if __name__ == "__main__":
    sys.exit(main())
