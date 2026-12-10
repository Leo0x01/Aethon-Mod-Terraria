#!/usr/bin/env python3
# ver_metodo_v6218.py — v6.218 — MUESTRA LADO A LADO EL CÓDIGO DE UN MÉTODO EN DOS DLL.
#   Solo lectura; es la lupa de compara_dll_v6218.py.
#   python3 scripts/ver_metodo_v6218.py <a.dll> <b.dll> <Tipo>::<Método> [máximo_de_líneas]
import importlib.util
import sys

RUTA = '/home/z/my-project/scripts/compara_dll_v6218.py'
espec = importlib.util.spec_from_file_location('compara_dll', RUTA)
modulo = importlib.util.module_from_spec(espec)
espec.loader.exec_module(modulo)
CilMethodBody, Lector, Nombres = modulo.CilMethodBody, modulo.Lector, modulo.Nombres


def listar(ruta, buscado):
    pe = modulo.dnfile.dnPE(ruta)
    nombres = Nombres(pe)
    for tipo in pe.net.mdtables.TypeDef.rows:
        for m in tipo.MethodList:
            nombre = '%s::%s' % (tipo.TypeName, m.row.Name)
            if nombre != buscado or not m.row.Rva:
                continue
            filas = []
            for ins in CilMethodBody(Lector(pe, m.row.Rva)).instructions:
                tok = getattr(ins.operand, 'table', None)
                operando = nombres.texto(ins.operand) if tok is not None else repr(ins.operand)
                filas.append('%-13s %s' % (ins.opcode.name, operando))
            return filas
    return None


a = listar(sys.argv[1], sys.argv[3]) or []
b = listar(sys.argv[2], sys.argv[3]) or []
maximo = int(sys.argv[4]) if len(sys.argv) > 4 else 60
print('%s · A %d instrucciones · B %d instrucciones' % (sys.argv[3], len(a), len(b)))
for i in range(min(maximo, max(len(a), len(b)))):
    x = a[i] if i < len(a) else '—'
    y = b[i] if i < len(b) else '—'
    print('%s  %-62s %s %s' % ('  ' if x == y else '≠>', x[:62], '|', y[:62]))
