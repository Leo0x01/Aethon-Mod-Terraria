#!/usr/bin/env python3
# lee_cuenta_ids_tml.py — lee en el ensamblado REAL de tModLoader quién escribe
# BuffID.Count (el largo de Player.buffImmune) y de dónde salen los números de
# los buffs del mod. Solo lectura.
#   python3 scripts/lee_cuenta_ids_tml.py [ruta del tModLoader.dll] [campo]
import sys
import dnfile
from dncil.cil.body import CilMethodBody
from dncil.cil.body.reader import CilMethodBodyReaderBase
from dncil.clr.token import Token

RUTA = sys.argv[1] if len(sys.argv) > 1 else '/tmp/tml/tModLoader.dll'
CAMPO = sys.argv[2] if len(sys.argv) > 2 else 'Count'
DUENO_CAMPO_TXT = sys.argv[3] if len(sys.argv) > 3 else 'BuffID'
pe = dnfile.dnPE(RUTA)
T = pe.net.mdtables


class Lector(CilMethodBodyReaderBase):
    """El lector de bytes de un cuerpo de método, sobre el archivo PE."""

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


TABLAS = {0x01: 'TypeRef', 0x02: 'TypeDef', 0x04: 'Field', 0x06: 'MethodDef',
          0x0A: 'MemberRef', 0x1B: 'TypeSpec', 0x2B: 'MethodSpec', 0x11: 'StandAloneSig'}


def fila_de(token):
    try:
        if not isinstance(token, Token):
            return None
        nombre = TABLAS.get(token.table)
        if nombre is None or token.rid < 1:
            return None
        tabla = getattr(T, nombre)
        if token.rid > len(tabla.rows):
            return None
        return tabla.rows[token.rid - 1]
    except Exception:
        return None


DUENO_CAMPO = {}
for tipo in T.TypeDef.rows:
    for entrada in tipo.FieldList:
        try:
            DUENO_CAMPO[int(entrada.row_index)] = str(tipo.TypeName)
        except Exception:
            pass


def legible(o):
    if o is None:
        return ''
    if isinstance(o, str):
        return '"' + o + '"'
    if isinstance(o, Token):
        f = fila_de(o)
        if f is None:
            return str(getattr(o, 'value', o))
        v = getattr(f, 'Name', None)
        if v is None:
            v = getattr(f, 'TypeName', None)
        du = DUENO_CAMPO.get(o.rid, '') if o.table == 0x04 else ''
        return (du + '::' if du else '') + (str(v) if v is not None else str(getattr(o, 'value', o)))
    if hasattr(o, 'value'):
        return str(o.value)
    return str(o)


escrituras = 0
for tipo in T.TypeDef.rows:
    espacio = str(tipo.TypeNamespace)
    if not (espacio == 'Terraria' or espacio.startswith('Terraria.') or espacio == ''):
        continue
    for entrada in tipo.MethodList:
        metodo = entrada.row
        try:
            ins = list(CilMethodBody(Lector(pe, metodo)).instructions)
        except Exception:
            continue
        for i, o in enumerate(ins):
            if o.opcode.name not in ('stsfld', 'ldsflda', 'stind.i4') or not isinstance(o.operand, Token) or o.operand.table != 0x04:
                continue
            f = fila_de(o.operand)
            if f is None or str(f.Name) != CAMPO or DUENO_CAMPO.get(o.operand.rid) != DUENO_CAMPO_TXT:
                continue
            escrituras += 1
            print('\n=== %s.%s::%s escribe %s.%s (instrucción %d de %d) ===' % (espacio, tipo.TypeName, metodo.Name, DUENO_CAMPO_TXT, CAMPO, i, len(ins)))
            for j in range(max(0, i - 30), min(len(ins), i + 6)):
                p = ins[j]
                print('  %s IL_%04X  %-12s %s' % ('>>' if j == i else '  ', p.offset, p.opcode.name, legible(p.operand)))
print('\nescrituras de %s.%s: %d' % (DUENO_CAMPO_TXT, CAMPO, escrituras))
