#!/usr/bin/env python3
"""ver_metodo — imprime el cuerpo REAL de un método (con el mismo extractor
que usa el gate de lotes), para leerlo sin abrir el archivo entero.

Uso: python3 tools/ver_metodo_v6195.py <archivo.cs> <Clase> <Metodo> [desde] [hasta]
"""
import importlib.util
import os
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location("gate", os.path.join(AQUI, "audit_lote_v6195.py"))
gate = importlib.util.module_from_spec(spec)
sys.modules["gate"] = gate
spec.loader.exec_module(gate) if False else None
# el gate ejecuta main() sólo bajo __main__, así que se puede cargar entero
spec.loader.exec_module(gate)


def main():
    ruta, clase, metodo = sys.argv[1], sys.argv[2], sys.argv[3]
    desde = int(sys.argv[4]) if len(sys.argv) > 4 else 0
    hasta = int(sys.argv[5]) if len(sys.argv) > 5 else 10 ** 9
    cs = open(ruta, encoding="utf-8-sig").read()
    cuerpo_txt = gate.limpiar(gate.cuerpo_clase(cs, clase))
    m = gate.re.search(r"(?:private|internal|public|protected)(?:\s+static)?\s+(?:override\s+)?[^\n(=;{}]+?\s"
                       + gate.re.escape(metodo) + r"\s*\(", cuerpo_txt)
    if not m:
        print(f"no está {metodo} en {clase}")
        sys.exit(1)
    ini = cuerpo_txt.rfind("\n", 0, m.start()) + 1
    cuerpo = gate.cuerpo_metodo(cuerpo_txt, metodo)
    if cuerpo is None:
        print(f"{metodo} no tiene cuerpo en bloque (¿método expresión?)")
        sys.exit(2)
    fin = cuerpo_txt.index("{", m.end()) + 1 + len(cuerpo) + 1
    lineas = cuerpo_txt[ini:fin].split("\n")
    print("\n".join(lineas[desde:hasta]))


main()
