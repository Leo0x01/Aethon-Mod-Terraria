#!/usr/bin/env python3
# lee_il_tml_v6218.py — v6.218 — LECTOR DE LA IL DE tModLoader.dll para la auditoría.
#   Lee el código intermedio REAL del juego para no dar por error lo que no lo es.
#   Solo lectura. Necesita dnfile y dncil (pip install dnfile dncil).
#
#   python3 scripts/lee_il_tml_v6218.py metodo <Tipo> <NombreDelMétodo> [máximo_de_instrucciones]
#       vuelca el cuerpo de un método (el primero que empiece por ese nombre).
#   python3 scripts/lee_il_tml_v6218.py escribe <Tipo> <Campo> [contexto] [máximo]
#       lista los métodos donde se ESCRIBE el campo, con las instrucciones previas (el valor).
#   python3 scripts/lee_il_tml_v6218.py llama <Tipo> <NombreDelMétodo> [contexto] [máximo]
#       lista los métodos que llaman a otro (instrucciones call/callvirt).
#   python3 scripts/lee_il_tml_v6218.py campo <Tipo> <Campo> [contexto] [máximo]
#       lista los métodos donde se LEE el campo.
#   python3 scripts/lee_il_tml_v6218.py tamano <Tipo> <CampoEstático>
#       dice con qué valor se inicia un campo estático (el constructor del tipo).
import sys

import dnfile
from dncil.cil.body import CilMethodBody
from dncil.cil.body.reader import CilMethodBodyReaderBase

dll = sys.argv[2] if False else '/tmp/tml/tModLoader.dll'
pe = dnfile.dnPE(dll)
T = pe.net.mdtables


class Lector(CilMethodBodyReaderBase):
    def __init__(self, fila):
        self.pos = pe.get_offset_from_rva(fila.Rva)

    def read(self, n):
        datos = pe.get_data(pe.get_rva_from_offset(self.pos), n)
        self.pos += n
        return datos

    def tell(self):
        return self.pos

    def seek(self, pos):
        self.pos = pos
        return pos


TABLAS = {0x01: 'TypeRef', 0x02: 'TypeDef', 0x04: 'Field', 0x06: 'MethodDef', 0x0A: 'MemberRef',
          0x1B: 'TypeSpec', 0x2B: 'MethodSpec', 0x11: 'StandAloneSig', 0x2C: 'MethodSpecification'}
DUENO_METODO = {}
for tipo in T.TypeDef.rows:
    for e in tipo.MethodList:
        DUENO_METODO[int(e.row_index)] = str(tipo.TypeName)


def describir(tok):
    nombre_tabla = TABLAS.get(tok.table)
    if not nombre_tabla or tok.rid < 1 or tok.rid > len(getattr(T, nombre_tabla).rows):
        return ''
    f = getattr(T, nombre_tabla).rows[tok.rid - 1]
    if nombre_tabla == 'MethodDef':
        return 'MethodDef %s::%s' % (DUENO_METODO.get(tok.rid, '?'), f.Name)
    if nombre_tabla in ('TypeDef', 'TypeRef'):
        return '%s %s.%s' % (nombre_tabla, f.TypeNamespace, f.TypeName)
    if nombre_tabla in ('MemberRef', 'MethodSpec'):
        try:
            fila_clase = f.Class.row
            dueno = '%s.%s' % (getattr(fila_clase, 'TypeNamespace', ''), getattr(fila_clase, 'TypeName', getattr(fila_clase, 'Name', '?')))
        except Exception as ex:
            dueno = 'sin dueño (%s)' % type(ex).__name__
        if nombre_tabla == 'MethodSpec':
            try:
                return 'MethodSpec %s::%s' % (dueno, f.Method.row.Name)
            except Exception:
                return 'MethodSpec %s::?' % dueno
        return 'MemberRef %s::%s' % (dueno, f.Name)
    if nombre_tabla == 'Field':
        return 'Field %s' % f.Name
    return '%s' % nombre_tabla


def texto(p):
    tok = getattr(p.operand, 'table', None) and p.operand or None
    d = describir(tok) if tok is not None else ''
    if d:
        return d
    return str(p.operand) if p.operand is not None else ''


def cuerpo_de(fila):
    if not fila.Rva:
        return None
    try:
        return list(CilMethodBody(Lector(fila)).instructions)
    except Exception:
        return None


def volcar(cuerpo, maximo=400):
    for p in cuerpo[:maximo]:
        print('   IL_%04X  %-12s %s' % (p.offset, p.opcode.name, texto(p)))


def metodo(nombre_tipo, nombre_metodo):
    # primero el nombre EXACTO; si no, el primero que empiece por él
    parecidos = []
    for tipo in T.TypeDef.rows:
        if str(tipo.TypeName) == nombre_tipo:
            for e in tipo.MethodList:
                if str(e.row.Name) == nombre_metodo:
                    return e.row
                if str(e.row.Name).startswith(nombre_metodo):
                    parecidos.append(e.row)
    return parecidos[0] if parecidos else None


def contexto(cuerpo, i, n):
    for j in range(max(0, i - n), min(len(cuerpo), i + n + 1)):
        print('     %s IL_%04X  %-12s %s' % ('>>' if j == i else '  ', cuerpo[j].offset, cuerpo[j].opcode.name, texto(cuerpo[j])))


def buscar(patron_tipo, patron_texto, contexto_n, maximo, nombre_operacion):
    hallazgos = 0
    for tipo in T.TypeDef.rows:
        if patron_tipo and patron_tipo not in str(tipo.TypeName):
            continue
        for e in tipo.MethodList:
            cuerpo = cuerpo_de(e.row)
            if not cuerpo:
                continue
            for i, p in enumerate(cuerpo):
                t = texto(p)
                if getattr(p.operand, 'table', None) and p.operand.table in (0x04, 0x0A, 0x2B) and p.operand.rid:
                    pass
                if patron_texto in t:
                    hallazgos += 1
                    if hallazgos <= maximo:
                        print('  ── %s.%s::%s (%d instrucciones)' % (tipo.TypeNamespace, tipo.TypeName, e.row.Name, len(cuerpo)))
                        contexto(cuerpo, i, contexto_n)
    print('  (%d instrucciones en total)' % hallazgos)


modo = sys.argv[1] if len(sys.argv) > 1 else ''
if modo == 'metodo':
    fila = metodo(sys.argv[2], sys.argv[3])
    maximo = int(sys.argv[4]) if len(sys.argv) > 4 else 400
    if not fila:
        print('no se encontró %s::%s' % (sys.argv[2], sys.argv[3]))
        sys.exit(1)
    cuerpo = cuerpo_de(fila)
    print('== %s::%s (%s)' % (sys.argv[2], fila.Name, 'cuerpo entero' if cuerpo else 'sin cuerpo'))
    if cuerpo:
        volcar(cuerpo, maximo)
elif modo in ('escribe', 'lee', 'campo'):
    nombre_tipo, nombre_campo = sys.argv[2], sys.argv[3]
    contexto_n = int(sys.argv[4]) if len(sys.argv) > 4 else 3
    maximo = int(sys.argv[5]) if len(sys.argv) > 5 else 20
    operacion = 'stfld' if modo == 'campo' else ('ldfld' if modo == 'lee' else None)
    # campo: lecturas Y escrituras del campo; lee/escribe: una sola dirección
    for tipo in T.TypeDef.rows:
        if str(tipo.TypeName) != nombre_tipo:
            continue
        for e in tipo.MethodList:
            cuerpo = cuerpo_de(e.row)
            if not cuerpo:
                continue
            for i, p in enumerate(cuerpo):
                t = texto(p)
                if 'Field %s' % nombre_campo in t and (operacion is None or p.opcode.name.startswith(operacion)):
                    contexto(cuerpo, i, contexto_n)
                    print('     ↑ %s::%s · %s' % (tipo.TypeName, e.row.Name, p.opcode.name))
elif modo == 'llama':
    nombre_tipo, nombre_metodo = sys.argv[2], sys.argv[3]
    contexto_n = int(sys.argv[4]) if len(sys.argv) > 4 else 3
    maximo = int(sys.argv[5]) if len(sys.argv) > 5 else 20
    buscar(None, '%s::%s' % (nombre_tipo, nombre_metodo), contexto_n, maximo, 'llama')
elif modo == 'busca':
    # todas las sobrecargas de un método: las instrucciones que contienen el texto pedido
    contexto_n = int(sys.argv[5]) if len(sys.argv) > 5 else 6
    for tipo in T.TypeDef.rows:
        if str(tipo.TypeName) != sys.argv[2]:
            continue
        for e in tipo.MethodList:
            if not str(e.row.Name).startswith(sys.argv[3]):
                continue
            cuerpo = cuerpo_de(e.row)
            if not cuerpo:
                continue
            for i, p in enumerate(cuerpo):
                if sys.argv[4] in texto(p):
                    print('  ── %s::%s (%d instrucciones)' % (tipo.TypeName, e.row.Name, len(cuerpo)))
                    contexto(cuerpo, i, contexto_n)
elif modo == 'lista':
    # los métodos de un tipo (o solo los que contienen un texto): para ubicar
    # el nombre real de un método antes de volcarlo
    for tipo in T.TypeDef.rows:
        if str(tipo.TypeName) != sys.argv[2]:
            continue
        for e in tipo.MethodList:
            if len(sys.argv) > 3 and sys.argv[3] not in str(e.row.Name):
                continue
            cuerpo = cuerpo_de(e.row)
            print('   %s (%s)' % (e.row.Name, '%d instrucciones' % len(cuerpo) if cuerpo else 'sin cuerpo'))
elif modo == 'tamano':
    cuerpo = cuerpo_de(metodo(sys.argv[2], '.cctor'))
    if cuerpo:
        for i, p in enumerate(cuerpo):
            if 'Field %s' % sys.argv[3] in texto(p):
                contexto(cuerpo, i, 3)
else:
    print(__doc__)
    sys.exit(2)
