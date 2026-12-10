#!/usr/bin/env python3
# lee_reloj_tml.py — lee en el ensamblado REAL de tModLoader cómo avanza el
# reloj del juego (Main.GlobalTimeWrappedHourly / Main.GlobalTime), para saber
# por qué en el servidor del arnés no se mueve. Solo lectura.
#   python3 scripts/lee_reloj_tml.py [ruta del tModLoader.dll] [nombre del campo]
import sys
import dnfile
from dncil.cil.body import CilMethodBody
from dncil.cil.body.reader import CilMethodBodyReaderBase
from dncil.clr.token import Token, StringToken

RUTA = sys.argv[1] if len(sys.argv) > 1 else '/tmp/tml/tModLoader.dll'
NOMBRE = sys.argv[2] if len(sys.argv) > 2 else 'GlobalTimeWrappedHourly'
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
        return self.pos


def fila_de(token):
    """La fila de la tabla a la que apunta un token de metadatos."""
    try:
        if not isinstance(token, Token):
            return None
        tabla = {0x01: T.TypeRef, 0x02: T.TypeDef, 0x04: T.Field, 0x06: T.MethodDef,
                 0x0A: T.MemberRef, 0x2B: T.MethodSpec, 0x11: T.StandAloneSig}.get(token.table)
        if tabla is None or token.rid < 1 or token.rid > len(tabla.rows):
            return None
        return tabla.rows[token.rid - 1]
    except Exception:
        return None


def nombre_de(token):
    f = fila_de(token)
    if f is None:
        return '' if isinstance(token, StringToken) else str(getattr(token, 'value', token))
    for atributo in ('Name', 'TypeName'):
        v = getattr(f, atributo, None)
        if v is not None:
            return str(v)
    return ''


escrituras = 0
for tipo in T.TypeDef.rows:
    if str(tipo.TypeName) != 'Main':
        continue
    for entrada in tipo.MethodList:
        metodo = entrada.row
        try:
            cuerpo = CilMethodBody(Lector(pe, metodo))
        except Exception:
            continue
        ins = list(cuerpo.instructions)
        for i, o in enumerate(ins):
            if o.opcode.name != 'stsfld' or o.operand is None or nombre_de(o.operand) != NOMBRE:
                continue
            escrituras += 1
            print('=== Main.%s escribe %s (instrucción %d de %d) ===' % (metodo.Name, NOMBRE, i, len(ins)))
            for j in range(max(0, i - 40), min(len(ins), i + 12)):
                p = ins[j]
                oper = nombre_de(p.operand) if p.operand is not None else ''
                if isinstance(p.operand, str):
                    oper = '"' + p.operand + '"'
                elif hasattr(p.operand, 'value') and not isinstance(p.operand, Token):
                    oper = str(p.operand)
                print('   IL_%04X  %-12s %s' % (p.offset, p.opcode.name, oper))
print('escrituras de', NOMBRE, 'en Main:', escrituras)
