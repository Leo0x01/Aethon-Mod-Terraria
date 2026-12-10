#!/usr/bin/env python3
# lee_crea_jugadores_tml.py — lee en el ensamblado REAL de tModLoader qué
# métodos llaman al constructor de Player. Sirve para saber si un jugador
# remoto de un servidor nace antes o después de cargar los mods (de eso depende
# el largo de su arreglo de inmunidades a buffs). Solo lectura.
#   python3 scripts/lee_crea_jugadores_tml.py [ruta del tModLoader.dll]
import sys
import dnfile
from dncil.cil.body import CilMethodBody
from dncil.cil.body.reader import CilMethodBodyReaderBase
from dncil.clr.token import Token

RUTA = sys.argv[1] if len(sys.argv) > 1 else '/tmp/tml/tModLoader.dll'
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


# El tipo que declara cada método, por fila de la tabla MethodDef. El
# row_index de las listas de cada tipo va una fila por detrás del token.
DUENO_METODO = {}
for tipo in T.TypeDef.rows:
    for entrada in tipo.MethodList:
        try:
            DUENO_METODO[int(entrada.row_index) + 1] = str(tipo.TypeName)
        except Exception:
            pass

leidos = 0
fallidos = 0
creaciones = 0
for tipo in T.TypeDef.rows:
    for entrada in tipo.MethodList:
        metodo = entrada.row
        try:
            ins = list(CilMethodBody(Lector(pe, metodo)).instructions)
        except Exception:
            fallidos += 1
            continue
        leidos += 1
        for i, o in enumerate(ins):
            if not isinstance(o, Token) or o.table != 0x06:
                continue
            if DUENO_METODO.get(o.rid) != 'Player' or str(T.MethodDef.rows[o.rid - 1].Name) != '.ctor':
                continue
            creaciones += 1
            print('\n%s.%s::%s llama al constructor (instrucción %d de %d)' % (tipo.TypeNamespace, tipo.TypeName, metodo.Name, i, len(ins)))
            for j in range(max(0, i - 10), min(len(ins), i + 7)):
                p = ins[j]
                op = p.operand
                nombre = ''
                try:
                    if isinstance(op, Token):
                        if op.table == 0x06:
                            nombre = '%s::%s' % (DUENO_METODO.get(op.rid, '?'), T.MethodDef.rows[op.rid - 1].Name)
                        elif op.table == 0x04:
                            nombre = 'campo fila ' + str(op.rid)
                        elif op.table in (0x01, 0x02):
                            fil = getattr(T, 'TypeRef' if op.table == 0x01 else 'TypeDef').rows[op.rid - 1]
                            nombre = str(getattr(fil, 'TypeName', ''))
                    elif op is not None:
                        nombre = str(getattr(op, 'value', op))
                except Exception:
                    nombre = '?'
                print('  %s IL_%04X  %-12s %s' % ('>>' if j == i else '  ', p.offset, p.opcode.name, nombre))
print('\ncuerpos leídos: %d · sin cuerpo o ilegibles: %d · llamadas al constructor de Player: %d' % (leidos, fallidos, creaciones))
