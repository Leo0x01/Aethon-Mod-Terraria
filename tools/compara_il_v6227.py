#!/usr/bin/env python3
# compara_il_v6227.py — v6.227 — compara dos builds del mod MÉTODO A MÉTODO en
# su IL (el código que de verdad va dentro del DLL), no en C# descompilado.
#
#   python3 tools/compara_il_v6227.py <dll viejo> <dll nuevo> [carpeta de referencias] [--detalle] [--estricto]
#
# ¿Por qué el IL y no el C#? El descompilador simplifica: un «cfg != null &&
# cfg.Opcion» y un «GetInstance()?.Opcion ?? false» salen escritos igual en C#
# aunque el DLL los guarde distinto. El IL no perdona: si dos DLL tienen los
# mismos métodos con el mismo IL, son el mismo código.
#
# Descompila los dos DLL con ilspycmd (-il), parte el volcado en métodos (cada
# bloque va de una línea «.method» a su «} // end of method») y compara los dos
# conjuntos sin mirar el orden en que el descompilador los escribió (no es
# estable entre corridas). El comentario con la dirección de cada método en el
# archivo («Method begins at RVA») se quita: cambia si cualquier otro método
# cambia de tamaño. Lo que no es método (clases, campos) se compara línea a
# línea, también sin orden.
#
# TRES CATEGORÍAS DE DIFERENCIA:
#   1. CÓDIGO DISTINTO: un método existe en un solo DLL o tiene instrucciones
#      distintas. Es la única que hace fallar la comparación.
#   2. SOLO EL NÚMERO DE LAS CLAUSURAS: el mismo bloque con otro número en
#      «<>c__DisplayClass81_0» / «<>9__85_0». El compilador numera las clausuras
#      y las lambdas por su posición en el código fuente de la clase; en una
#      clase PARCIAL repartida en varios archivos esa posición depende del orden
#      en que tModLoader entrega los archivos al compilador (Directory.GetFiles,
#      sin ordenar), y ese orden es el del sistema de archivos, no el del git.
#   3. LAS MISMAS INSTRUCCIONES EN OTRO ORDEN: los inicializadores de campos de
#      una clase parcial se emiten archivo por archivo; con otro orden de
#      archivos salen en otro orden (son constantes independientes: el resultado
#      es el mismo).
#
# Sale con 0 si los dos DLL tienen el mismo código (permitidas las categorías 2
# y 3, que se informan con el tipo afectado), con 1 si el código es distinto y
# con 1 también si se pide --estricto y aparecen las categorías 2 o 3.
import collections
import difflib
import os
import re
import subprocess
import sys

ILSPY = os.environ.get("ILSPY", "/home/z/my-project/.work/tools/ilspycmd")
PATRON_NUMERO = re.compile(r"(<>c__DisplayClass|<>9__)\d+_\d+")
# Las etiquetas de datos de ILSpy llevan su dirección en el archivo
# («I_0024D4F0»): cambian cuando cualquier cosa anterior cambia de tamaño.
PATRON_DIRECCION = re.compile(r"\bI_[0-9A-F]{8}\b")


def volcado_il(dll, refs):
    entorno = dict(os.environ)
    entorno["DOTNET_ROOT"] = entorno.get("DOTNET_ROOT", "/tmp/sdk")
    entorno["PATH"] = entorno["DOTNET_ROOT"] + ":" + entorno.get("PATH", "")
    entorno["DOTNET_ROLL_FORWARD"] = "LatestMajor"
    orden = [ILSPY, "--disable-updatecheck", "-il"]
    if refs:
        orden += ["-r", refs]
    orden.append(dll)
    return subprocess.run(orden, capture_output=True, text=True, env=entorno, check=True).stdout.split("\n")


def parte(lineas):
    """Devuelve (métodos, resto): la lista de bloques de método y las líneas de fuera."""
    metodos = []
    resto = []
    bloque = None
    for linea in lineas:
        if bloque is None:
            if re.match(r"^\t+\.method ", linea):
                bloque = [linea]
            else:
                resto.append(linea)
            continue
        if "Method begins at RVA" in linea:
            continue
        bloque.append(linea)
        if re.match(r"^\s*\} // end of method ", linea):
            metodos.append("\n".join(bloque))
            bloque = None
    if bloque is not None:
        raise SystemExit("un método quedó sin cerrar")
    return metodos, resto


def nombre_de(bloque):
    """«Tipo::Método» según el cierre del bloque (sin comillas ni tamaño)."""
    m = re.search(r"// end of method (.*)$", bloque)
    return m.group(1).strip().replace("'", "") if m else "?"


def etiqueta(bloque):
    """El nombre del método y el tamaño de su código, para nombrar los bloques en el informe."""
    tamano = re.search(r"// Code size: (\d+)", bloque)
    return f"{nombre_de(bloque)} · {tamano.group(1) if tamano else '?'} bytes"


def normalizada(texto):
    """El texto con los números de las clausuras y de las lambdas del compilador
    tapados (<>c__DisplayClass81_0 y <>c__DisplayClass161_0 son la misma
    clausura si el resto del texto coincide) y con la dirección de las
    etiquetas de datos tapada (I_0024D4F0 → I_DIRECCION)."""
    return PATRON_DIRECCION.sub("I_DIRECCION", PATRON_NUMERO.sub(r"\1N_M", texto))


def instrucciones(bloque):
    """Las instrucciones del bloque sin su dirección (IL_0012:), normalizadas y
    ordenadas: para reconocer el mismo código emitido en otro orden."""
    return sorted(normalizada(re.sub(r"^\s*IL_[0-9a-f]{4}: ", "", l))
                  for l in bloque.split("\n") if re.search(r"IL_[0-9a-f]{4}: ", l))


def main():
    if len(sys.argv) < 3:
        print(__doc__)
        return 2
    refs = next((a for a in sys.argv[3:] if not a.startswith("--")), "")
    detalle = "--detalle" in sys.argv
    estricto = "--estricto" in sys.argv
    viejo, viejo_resto = parte(volcado_il(sys.argv[1], refs))
    nuevo, nuevo_resto = parte(volcado_il(sys.argv[2], refs))
    viejo.sort()
    nuevo.sort()
    solo_viejo = [b for b in viejo if b not in set(nuevo)]
    solo_nuevo = [b for b in nuevo if b not in set(viejo)]

    # Categoría 2: el mismo bloque salvo el número de las clausuras.
    solo_numeracion = []
    for b in list(solo_viejo):
        par = next((c for c in solo_nuevo if normalizada(c) == normalizada(b)), None)
        if par is not None:
            solo_numeracion.append(b)
            solo_viejo.remove(b)
            solo_nuevo.remove(par)

    # Categoría 3: las mismas instrucciones en otro orden (mismo método).
    solo_orden = []
    for b in list(solo_viejo):
        par = next((c for c in solo_nuevo
                    if nombre_de(c) == nombre_de(b) and instrucciones(c) == instrucciones(b)), None)
        if par is not None:
            solo_orden.append((b, par))
            solo_viejo.remove(b)
            solo_nuevo.remove(par)

    # Lo que no es método: línea a línea, tapando el número de las clausuras.
    # (restar los dos contadores en ambos sentidos: la diferencia simétrica de
    # conjuntos perdería las líneas repetidas.)
    def diferencia(a, b):
        ca, cb = collections.Counter(a), collections.Counter(b)
        return (ca - cb) + (cb - ca)
    resto_bruto = diferencia(viejo_resto, nuevo_resto)
    resto_norm = diferencia([normalizada(l) for l in viejo_resto], [normalizada(l) for l in nuevo_resto])

    print(f"[IL] métodos: viejo {len(viejo)} · nuevo {len(nuevo)}")
    print(f"[IL] CÓDIGO DISTINTO: {len(solo_viejo)} bloques solo en el viejo · {len(solo_nuevo)} solo en el nuevo · "
          f"{sum(resto_norm.values())} líneas de declaración distintas")
    print(f"[IL] mismo bloque salvo el número de las clausuras del compilador: {len(solo_numeracion)}")
    print(f"[IL] mismas instrucciones en otro orden: {len(solo_orden)}")
    print(f"[IL] líneas de declaración que solo cambian por ese número: {sum(resto_bruto.values()) - sum(resto_norm.values())}")
    for b in solo_numeracion:
        print("   clausura numerada:", etiqueta(b)[:160])
    for b, _ in solo_orden:
        print("   otro orden:", etiqueta(b)[:160])
    for b in solo_viejo:
        print("   solo viejo:", etiqueta(b)[:160])
    for b in solo_nuevo:
        print("   solo nuevo:", etiqueta(b)[:160])
    for linea in list(resto_norm)[:20]:
        print("   declaración distinta:", linea.strip()[:160])

    if detalle:
        for b, par in solo_orden:
            print("=" * 70)
            print("MISMAS INSTRUCCIONES EN OTRO ORDEN:", nombre_de(b))
            for linea in difflib.unified_diff(b.split("\n"), par.split("\n"), "viejo", "nuevo", lineterm="", n=0):
                print(linea[:220])
        pendientes = list(solo_nuevo)
        for b in solo_viejo:
            par = next((c for c in pendientes if nombre_de(c) == nombre_de(b)), None)
            if par is None:
                print("=" * 70)
                print("SOLO EN EL VIEJO:", etiqueta(b))
                print(b)
                continue
            pendientes.remove(par)
            print("=" * 70)
            print(nombre_de(b))
            for linea in difflib.unified_diff(b.split("\n"), par.split("\n"), "viejo", "nuevo", lineterm="", n=2):
                print(linea[:220])
        for c in pendientes:
            print("=" * 70)
            print("SOLO EN EL NUEVO:", etiqueta(c))
            print(c)

    if solo_viejo or solo_nuevo or resto_norm:
        print("[IL] RESULTADO: CÓDIGO DISTINTO")
        return 1
    por_archivos = solo_numeracion or solo_orden or resto_bruto
    tipos = sorted({nombre_de(b).split("::")[0] for b in solo_numeracion + [p[0] for p in solo_orden]
                    if not nombre_de(b).startswith("<>")})
    if por_archivos and estricto:
        print("[IL] RESULTADO: DISTINTO EN ESTRICTO (solo por el orden de los archivos de " + ", ".join(tipos) + ")")
        return 1
    if por_archivos:
        print("[IL] RESULTADO: MISMO CÓDIGO salvo el número y el orden de los miembros que el compilador "
              "numera según el orden de los archivos (clase parcial: " + ", ".join(tipos) + ")")
    else:
        print("[IL] RESULTADO: MISMO CÓDIGO (método a método y línea a línea)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
