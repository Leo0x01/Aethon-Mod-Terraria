#!/usr/bin/env python3
# lee_arrays_tml.py — lee en el ensamblado REAL de tModLoader quién dimensiona
# los arreglos de buffs de Player (buffType / buffImmune), para saber qué largo
# tienen los de un jugador remoto de un servidor. Solo lectura.
#   python3 scripts/lee_arrays_tml.py [ruta del tModLoader.dll]
import sys
import dnfile
from dncil.cil.body import CilMethodBody
from dncil.cil.body.reader import CilMethodBodyReaderBase
from dncil.clr.token import Token

RUTA = sys.argv[1] if len(sys.argv) > 1 else '/tmp/tml/tModLoader.dll'
CAMPOS = ('buffType', 'buffImmune')
METODOS = ('ResizeArrays', 'Initialize', 'AddBuff', 'SetupPlayer', 'OnEnterWorld', 'LoadPlayer')
TIPOS = ('Player', 'Main', 'NetMessage', 'MessageBuffer', 'Netplay', 'RemoteClient')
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
    """La fila de la tabla a la que apunta un token de metadatos."""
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


# El tipo que declara cada campo (por número de fila), leído de la lista de
# campos de cada tipo (la columna Class de la tabla Field se carga a medias).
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
        du = ''
        if isinstance(o, Token) and o.table == 0x04:
            du = DUENO_CAMPO.get(o.rid, '')
        nombre = str(v) if v is not None else str(getattr(o, 'value', o))
        return (du + '::' if du and du != '?' else '') + nombre
    if hasattr(o, 'value'):
        return str(o.value)
    return str(o)


vistos = 0
leidos = 0

# Con dos nombres más (tipo y método) se vuelca el cuerpo completo del primer
# método que casa: python3 scripts/lee_arrays_tml.py /tmp/tml/tModLoader.dll Player AddBuff
VOLCAR_TIPO = sys.argv[2] if len(sys.argv) > 3 else ''
VOLCAR_METODO = sys.argv[3] if len(sys.argv) > 3 else ''
for tipo in T.TypeDef.rows:
    espacio = str(tipo.TypeNamespace)
    if VOLCAR_TIPO:
        nombre_tipo = str(tipo.TypeName)
        if nombre_tipo != VOLCAR_TIPO:
            continue
        for entrada in tipo.MethodList:
            metodo = entrada.row
            if str(metodo.Name) != VOLCAR_METODO:
                continue
            ins = list(CilMethodBody(Lector(pe, metodo)).instructions)
            print('=== %s.%s::%s (%d instrucciones) ===' % (espacio, nombre_tipo, metodo.Name, len(ins)))
            for p in ins:
                print('  IL_%04X  %-12s %s' % (p.offset, p.opcode.name, legible(p.operand)))
            sys.exit(0)
        continue
    if not (espacio == 'Terraria' or espacio.startswith('Terraria.') or espacio == ''):
        continue
    nombre_tipo = str(tipo.TypeName)
    for entrada in tipo.MethodList:
        metodo = entrada.row
        nombre = str(metodo.Name)
        candidata = nombre in METODOS or nombre_tipo in TIPOS
        if not candidata:
            continue
        try:
            cuerpo = CilMethodBody(Lector(pe, metodo))
        except Exception:
            continue
        ins = list(cuerpo.instructions)
        leidos += 1
        toque = False
        for i, o in enumerate(ins):
            if o.opcode.name not in ('stfld', 'ldflda', 'stobj') or not isinstance(o.operand, Token) or o.operand.table != 0x04:
                continue
            if DUENO_CAMPO.get(o.operand.rid) != 'Player':
                continue
            f = fila_de(o.operand)
            if f is None or str(f.Name) not in CAMPOS:
                continue
            if not toque:
                print('\n=== %s.%s::%s (%d instrucciones) ===' % (espacio, nombre_tipo, nombre, len(ins)))
                toque = True
            for j in range(max(0, i - 10), min(len(ins), i + 3)):
                p = ins[j]
                marca = '>>' if j == i else '  '
                print('  %s IL_%04X  %-12s %s' % (marca, p.offset, p.opcode.name, legible(p.operand)))
            print('  ···')
        if toque:
            vistos += 1
print('\nmétodos que escriben Player.buffType/buffImmune entre los revisados: %d (cuerpos leídos: %d)' % (vistos, leidos))
