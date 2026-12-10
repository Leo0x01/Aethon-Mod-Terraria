#!/usr/bin/env python3
# lee_token_tml.py — vuelca un método del tModLoader.dll indicando de qué
# tabla y fila es cada token (sirve para ver a quién llama un newobj que el
# lector genérico no resuelve). Solo lectura.
#   python3 scripts/lee_token_tml.py <dll> <tipo> <método> [texto que filtrar]
import sys
import dnfile
from dncil.cil.body import CilMethodBody
from dncil.cil.body.reader import CilMethodBodyReaderBase

dll, tipo_buscado, metodo_buscado = sys.argv[1], sys.argv[2], sys.argv[3]
filtro = sys.argv[4] if len(sys.argv) > 4 else ''
pe = dnfile.dnPE(dll)
T = pe.net.mdtables


class Lector(CilMethodBodyReaderBase):
    def __init__(self, archivo, fila):
        self.archivo = archivo
        self.pos = archivo.get_offset_from_rva(fila.Rva)

    def read(self, n):
        datos = self.archivo.get_data(self.archivo.get_rva_from_offset(self.pos), n)
        self.pos += n
        return datos

    def tell(self):
        return self.pos

    def seek(self, pos):
        self.pos = pos
        return pos


NOMBRES = {0x01: 'TypeRef', 0x02: 'TypeDef', 0x04: 'Field', 0x06: 'MethodDef', 0x0A: 'MemberRef', 0x1B: 'TypeSpec', 0x2B: 'MethodSpec'}
DUENO_METODO = {}
for tipo in T.TypeDef.rows:
    for e in tipo.MethodList:
        DUENO_METODO[int(e.row_index)] = str(tipo.TypeName)


def describir(tok):
    if tok is None:
        return ''
    nombre_tabla = NOMBRES.get(tok.table)
    if not nombre_tabla or tok.rid < 1 or tok.rid > len(getattr(T, nombre_tabla).rows):
        return 'token tabla %d fila %d' % (tok.table, tok.rid)
    f = getattr(T, nombre_tabla).rows[tok.rid - 1]
    if nombre_tabla == 'MethodDef':
        return 'MethodDef %s::%s' % (DUENO_METODO.get(tok.rid, '?'), f.Name)
    if nombre_tabla in ('TypeDef', 'TypeRef'):
        return '%s %s.%s' % (nombre_tabla, f.TypeNamespace, f.TypeName)
    if nombre_tabla == 'MemberRef':
        dueno = '?'
        try:
            fila_clase = f.Class.row
            dueno = '%s.%s' % (getattr(fila_clase, 'TypeNamespace', ''), getattr(fila_clase, 'TypeName', getattr(fila_clase, 'Name', '?')))
        except Exception as ex:
            dueno = 'sin dueño (%s)' % type(ex).__name__
        return 'MemberRef %s::%s' % (dueno, f.Name)
    return '%s %s' % (nombre_tabla, getattr(f, 'Name', getattr(f, 'TypeName', '')))


if tipo_buscado == '*':
    # búsqueda global: los métodos que contienen una instrucción cuyo texto
    # casa con el filtro (por ejemplo "newobj       MethodDef Player::.ctor")
    hallazgos = 0
    for tipo in T.TypeDef.rows:
        for e in tipo.MethodList:
            try:
                cuerpo = list(CilMethodBody(Lector(pe, e.row)).instructions)
            except Exception:
                continue
            for i, p in enumerate(cuerpo):
                texto = 'IL_%04X  %-12s %s' % (p.offset, p.opcode.name, describir(getattr(p.operand, 'table', None) and p.operand or None) or str(getattr(p.operand, 'value', p.operand if p.operand is not None else '')))
                if filtro in texto:
                    hallazgos += 1
                    print('%s.%s::%s · instrucción %d de %d' % (tipo.TypeNamespace, tipo.TypeName, e.row.Name, i, len(cuerpo)))
                    for j in range(max(0, i - 12), min(len(cuerpo), i + 8)):
                        q = cuerpo[j]
                        print('  %s IL_%04X  %-12s %s' % ('>>' if j == i else '  ', q.offset, q.opcode.name, describir(getattr(q.operand, 'table', None) and q.operand or None) or str(getattr(q.operand, 'value', q.operand if q.operand is not None else ''))))
    print('hallazgos:', hallazgos)
    sys.exit(0)

for tipo in T.TypeDef.rows:
    if str(tipo.TypeName) != tipo_buscado:
        continue
    for e in tipo.MethodList:
        if str(e.row.Name) != metodo_buscado:
            continue
        for p in CilMethodBody(Lector(pe, e.row)).instructions:
            texto = 'IL_%04X  %-12s %s' % (p.offset, p.opcode.name, describir(getattr(p.operand, 'table', None) and p.operand or None) or str(getattr(p.operand, 'value', p.operand if p.operand is not None else '')))
            if not filtro or filtro in texto:
                print(texto)
        sys.exit(0)
print('no se encontró %s::%s' % (tipo_buscado, metodo_buscado))
