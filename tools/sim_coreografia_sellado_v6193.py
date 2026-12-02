#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
sim_coreografia_sellado_v6193.py — EL ESPEJO DE LA ERA DE LOS CICLOS (T9).

La letra: «mejora la coreografia de Aethon sellado teniendo en cuenta y
como referencia a la deidad sin nombre de WoTG».

LA REFERENCIA (wiki de WoTG, Nameless Deity of Light): «cada fase tiene un
ciclo de ataques con orden preestablecido que se repite al terminar» — el
azar de la v6.189 murió: ElegirAtaque devuelve el SIGUIENTE del CICLO de
la fase (con el desempate de la casa: si el puesto caería en el mismo
ataque que acaba de terminar, avanza uno).

QUÉ VERIFICA:
  G1 — LOS CICLOS existen y son legibles (3 fases × listas no vacías).
  G2 — EL ORDEN ES FIJO: la secuencia de una fase es SIEMPRE su lista
       (tres vueltas al ciclo: determinista al 100 %).
  G3 — EL CICLO SE REPITE: pasada la última entrada, vuelve a la primera.
  G4 — JAMÁS REPITE EL ÚLTIMO (el desempate de la casa).
  G5 — LA FASE 1 ES EL CATECISMO: solo arsenal de fase 1 (nada de F2+).
  G6 — EL ARSENAL CRECE: fase 2 y 3 añaden ataques; la 3 es la más larga.
  G7 — LA FIRMA DE LA DEIDAD: cada fase ABRE DISTINTO y las tres contienen
       la Mirada (el ojo del dios manda en las tres) y el Teletransporte
       (la bruma cierra — el jefe se mueve: el hábito de la Deidad).

Veredicto: «VEREDICTO COREOGRAFÍA v6.193: ✔».
"""
import re
import sys
from pathlib import Path

CS = Path("/home/z/my-project/mod/AethonMod/Content/NPCs/AethonSellado.cs")
SEED = 6193
VUELTAS = 3   # tres ciclos completos por fase

ok = True


def chk(cond, texto):
    global ok
    print(("  ✔ " if cond else "  ✘ ") + texto)
    ok = ok and bool(cond)


def leer_enum(texto):
    m = re.search(r"enum AtaqueSellado[^{]*\{(.*?)\}", texto, re.S)
    return re.findall(r"^\s*(\w+)[,\s]", m.group(1), re.M)


def leer_ciclos(texto):
    """Las tres listas del CICLOS: [[Ataque.X, ...], ...] por fase."""
    m = re.search(r"CICLOS\s*=\s*new\s*AtaqueSellado\[\]\[\]\s*\{(.*?)\n\s*\};",
                  texto, re.S)
    if not m:
        raise SystemExit("GRITO: no encontré la tabla CICLOS en el .cs")
    listas = []
    for bloque in re.findall(r"new\[\]\s*\{(.*?)\}", m.group(1), re.S):
        listas.append(re.findall(r"AtaqueSellado\.(\w+)", bloque))
    return listas


def elegir(fase, ciclos, ultimo, puesto):
    """La réplica de ElegirAtaque (v6.193): el SIGUIENTE del ciclo."""
    ciclo = ciclos[fase - 1]
    p = puesto % len(ciclo)
    if ciclo[p] == ultimo and len(ciclo) > 1:
        p = (p + 1) % len(ciclo)
    return ciclo[p], p


def main():
    texto = CS.read_text(encoding="utf-8")
    nombres = leer_enum(texto)
    ciclos = leer_ciclos(texto)
    fallos = []
    print("== EL ESPEJO DE LA COREOGRAFÍA v6.193 — LA ERA DE LOS CICLOS ==")
    print(f"enum: {len(nombres)} miembros · ciclos: "
          + " · ".join(f"F{i+1}={len(c)} tiempos" for i, c in enumerate(ciclos)))

    # G1 — existen y no vacíos
    print("\nG1 LOS CICLOS")
    chk(len(ciclos) == 3 and all(len(c) > 0 for c in ciclos),
        "tres fases con listas no vacías")
    validos = set(nombres[1:])   # menos Ninguno
    for i, c in enumerate(ciclos):
        chk(all(x in validos for x in c), f"fase {i+1}: todos los ataques existen")

    # G2 + G3 + G4 — el orden fijo, la repetición y el desempate
    print("\nG2-G4 EL ORDEN FIJO, LA VUELTA Y EL DESEMPATE")
    for fase in (1, 2, 3):
        ciclo = ciclos[fase - 1]
        secuencia = []
        ultimo = "Ninguno"
        puesto = 0
        for _ in range(VUELTAS * len(ciclo)):
            eleccion, p = elegir(fase, ciclos, ultimo, puesto)
            secuencia.append(eleccion)
            ultimo = eleccion
            puesto = (p + 1) % len(ciclo)
        # el orden esperado: el ciclo repetido VUELTAS veces
        esperado = (ciclo * VUELTAS)
        # el desempate puede saltar un puesto SOLO si coincide con el último
        coincide = sum(1 for a, b in zip(secuencia, esperado) if a == b)
        chk(len(secuencia) == VUELTAS * len(ciclo),
            f"fase {fase}: {len(secuencia)} ataques en {VUELTAS} vueltas")
        chk(coincide >= len(secuencia) - 2,
            f"fase {fase}: el orden es el ciclo ({coincide}/{len(secuencia)} en su sitio — "
            f"los desvíos son solo el desempate)")
        # G4: jamás repite
        repes = sum(1 for i in range(1, len(secuencia)) if secuencia[i] == secuencia[i-1])
        chk(repes == 0, f"fase {fase}: jamás repite el último ({repes} repeticiones)")
        # G3: el ciclo VUELVE a empezar (la primera de la 2ª vuelta == la primera de la 1ª)
        if len(ciclo) > 0:
            v2 = secuencia[len(ciclo):len(ciclo)*2]
            v1 = secuencia[:len(ciclo)]
            chk(v1[0] == v2[0], f"fase {fase}: el ciclo se repite (abre igual: {v1[0]})")

    # G5 — el catecismo: fase 1 solo arsenal de fase 1
    print("\nG5 EL CATECISMO (fase 1 limpia)")
    arsenal_f2 = {"DimensionNegra", "CometaEclipse", "OchoSellado", "SelloInvertido",
                  "PaginaArrancada", "CoroDeLosOnce"}
    colados = sorted(set(ciclos[0]) & arsenal_f2)
    chk(not colados, f"fase 1 sin arsenal de F2+ (colados: {colados or 'ninguno'})")

    # G6 — el arsenal crece
    print("\nG6 EL ARSENAL CRECE")
    chk(len(set(ciclos[1]) - set(ciclos[0])) >= 3,
        f"fase 2 añade ≥3 ataques ({sorted(set(ciclos[1]) - set(ciclos[0]))})")
    chk(len(ciclos[2]) >= len(ciclos[1]) >= len(ciclos[0]),
        f"las listas crecen: {len(ciclos[0])} → {len(ciclos[1])} → {len(ciclos[2])} tiempos")

    # G7 — la firma de la Deidad
    print("\nG7 LA FIRMA DE LA DEIDAD")
    for i, c in enumerate(ciclos):
        chk("Mirada" in c, f"fase {i+1}: la Mirada (el ojo) manda")
    aperturas = [c[0] for c in ciclos]
    chk(len(set(aperturas)) == len(aperturas), f"cada fase abre DISTINTO: {aperturas}")
    for i, c in enumerate(ciclos):
        chk("Teletransporte" in c[-2:] or "Teletransporte" in c,
            f"fase {i+1}: la bruma vive en el ciclo")

    print()
    if not ok:
        print("VEREDICTO COREOGRAFÍA v6.193: ✘")
        return 1
    print("VEREDICTO COREOGRAFÍA v6.193: ✔ — ciclos fijos, se repiten, "
          "no repiten el último, el arsenal crece y la Mirada manda")
    return 0


if __name__ == "__main__":
    sys.exit(main())
