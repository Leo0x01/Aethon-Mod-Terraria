#!/usr/bin/env python3
# hechos_tml_v6218.py — v6.218 — LEE EN LA IL REAL DE tModLoader.dll los
# hechos que la auditoría necesita para no dar por error lo que no lo es.
# Solo lectura. Necesita dnfile y dncil.
#   python3 scripts/hechos_tml_v6218.py [/tmp/tml/tModLoader.dll]
import re
import sys

import dnfile
from dncil.cil.body import CilMethodBody
from dncil.cil.body.reader import CilMethodBodyReaderBase

dll = sys.argv[1] if len(sys.argv) > 1 else '/tmp/tml/tModLoader.dll'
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
        try:
            fila_clase = f.Class.row
            dueno = '%s.%s' % (getattr(fila_clase, 'TypeNamespace', ''), getattr(fila_clase, 'TypeName', getattr(fila_clase, 'Name', '?')))
        except Exception as ex:
            dueno = 'sin dueño (%s)' % type(ex).__name__
        return 'MemberRef %s::%s' % (dueno, f.Name)
    return '%s %s' % (nombre_tabla, getattr(f, 'Name', getattr(f, 'TypeName', '')))


def texto(p):
    tok = getattr(p.operand, 'table', None) and p.operand or None
    d = describir(tok)
    if d:
        return d
    return str(p.operand) if p.operand is not None else ''


# (tipo, prefijo del método, expresión que señala la instrucción interesante, líneas de contexto)
PREGUNTAS = [
    ('Projectile', '.ctor', r'Field (ai|localAI)$', 3, '¿de qué largo son Projectile.ai y localAI?'),
    ('TagCompound', 'Get', r'newobj|throw|MethodDef .*::(TryGet|ContainsKey)', 1, 'qué pasa si en un TagComposite falta la clave (Get)'),
    ('TagCompound', 'GetString', r'newobj|throw|MethodDef .*::(TryGet|ContainsKey)', 1, 'qué pasa si falta la clave (GetString)'),
    ('TagCompound', 'GetInt', r'newobj|throw|MethodDef .*::(TryGet|ContainsKey)', 1, 'qué pasa si falta la clave (GetInt)'),
    ('LocalizedText', 'Format', r'string::Format|newobj|catch|FormatException|MethodDef', 1, 'cómo formatea un texto localizado con argumentos'),
    ('Mod', 'GetLocalization', r'newobj|ldstr|MethodDef .*::(Create|Get|Log|Error|Warn)', 1, 'qué devuelve GetLocalization si falta la clave'),
    ('NPC', 'AddBuff', r'.', 0, 'el arranque de NPC.AddBuff (inmunidad y límites)'),
    ('Player', 'AddBuff', r'.', 0, 'el arranque de Player.AddBuff (inmunidad)'),
]

INDICE = {}
for tipo in T.TypeDef.rows:
    for e in tipo.MethodList:
        INDICE.setdefault((str(tipo.TypeName), str(e.row.Name)), []).append(e.row)


def ver_metodo(nombre_tipo, nombre_metodo, patron, contexto, todo=False):
    cuerpo = None
    for clave, filas in INDICE.items():
        if clave[0] == nombre_tipo and clave[1].startswith(nombre_metodo):
            for fila in filas:
                try:
                    cuerpo = list(CilMethodBody(Lector(fila)).instructions)
                except Exception:
                    continue
                if todo:
                    print('  ── %s::%s (%d instrucciones)' % (clave[0], clave[1], len(cuerpo)))
                    for j, p in enumerate(cuerpo[:150]):
                        print('     IL_%04X  %-12s %s' % (p.offset, p.opcode.name, texto(p)))
                    return
                rayas = [i for i, p in enumerate(cuerpo) if re.search(patron, texto(p))]
                if not rayas and nombre_metodo in ('AddBuff',):
                    rayas = list(range(min(14, len(cuerpo))))
                if not rayas:
                    continue
                print('  ── %s::%s' % clave)
                mostradas = set()
                for i in rayas[:6]:
                    for j in range(max(0, i - contexto), min(len(cuerpo), i + contexto + 1)):
                        if j not in mostradas:
                            mostradas.add(j)
                            p = cuerpo[j]
                            print('     %s IL_%04X  %-12s %s' % ('>>' if j == i else '  ', p.offset, p.opcode.name, texto(p)))
                return
    print('  ── no se encontró %s::%s' % (nombre_tipo, nombre_metodo))


def buscar_global(patron, contexto=3, maximo=6):
    """los métodos donde aparece una instrucción que casa con la expresión"""
    hallazgos = 0
    for tipo in T.TypeDef.rows:
        for e in tipo.MethodList:
            try:
                cuerpo = list(CilMethodBody(Lector(e.row)).instructions)
            except Exception:
                continue
            for i, p in enumerate(cuerpo):
                if re.search(patron, texto(p)):
                    hallazgos += 1
                    if hallazgos <= maximo:
                        print('  ── %s.%s::%s' % (tipo.TypeNamespace, tipo.TypeName, e.row.Name))
                        for j in range(max(0, i - contexto), min(len(cuerpo), i + contexto + 1)):
                            q = cuerpo[j]
                            print('     %s IL_%04X  %-12s %s' % ('>>' if j == i else '  ', q.offset, q.opcode.name, texto(q)))
    print('  (instrucciones que escriben o leen: %d)' % hallazgos)


print('== quién fija Projectile.maxAI')
buscar_global(r'stfld\s+Field maxAI', 4)
print('== quién lee Projectile.maxAI (si se amplía desde otro sitio)')
buscar_global(r'ldsfld\s+Field maxAI', 3, 3)


for nombre_tipo, nombre_metodo, patron, contexto, pregunta in PREGUNTAS[:1]:
    print('== ' + pregunta)
    ver_metodo(nombre_tipo, nombre_metodo, patron, contexto)

print('== TagCompound::Get (cuerpo entero)')
ver_metodo('TagCompound', 'Get', None, 0, todo=True)
print('== TagCompound::GetString (cuerpo entero)')
ver_metodo('TagCompound', 'GetString', None, 0, todo=True)
print('== el evaluador de LocalizedText.FormatWith (cuerpo entero)')
ver_metodo('<>c__DisplayClass9_0', '<FormatWith>b__0', None, 0, todo=True)
