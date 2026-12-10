#!/usr/bin/env python3
# prueba_lector_il_v6218.py — v6.218 — BUSCA POR QUÉ EL LECTOR DE IL DEJA SIN LEER
#   MÉTODOS (AttributeError). Solo lectura; es la lupa de compara_dll_v6218.py.
#   python3 scripts/prueba_lector_il_v6218.py <a.dll> [cuántos]
import importlib.util
import sys
import traceback

RUTA = '/home/z/my-project/scripts/compara_dll_v6218.py'
espec = importlib.util.spec_from_file_location('compara_dll', RUTA)
modulo = importlib.util.module_from_spec(espec)
espec.loader.exec_module(modulo)

pe = modulo.dnfile.dnPE(sys.argv[1])
nombres = modulo.Nombres(pe)
limite = int(sys.argv[2]) if len(sys.argv) > 2 else 3
vistos = 0
for tipo in pe.net.mdtables.TypeDef.rows:
    for m in tipo.MethodList:
        if not m.row.Rva:
            continue
        try:
            cuerpo = modulo.CilMethodBody(modulo.Lector(pe, m.row.Rva))
            for ins in cuerpo.instructions:
                tok = getattr(ins.operand, 'table', None)
                if tok is not None:
                    nombres.texto(ins.operand)
        except Exception:
            print('── %s::%s' % (tipo.TypeName, m.row.Name))
            traceback.print_exc(limit=4)
            vistos += 1
            if vistos >= limite:
                sys.exit(0)
print('ningún método falla')
