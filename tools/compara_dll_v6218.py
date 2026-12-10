#!/usr/bin/env python3
# compara_dll_v6218.py — v6.218 — COMPARA EL CÓDIGO COMPILADO DE DOS AethonMod.dll.
#   Solo lectura. Dice si dos compilaciones del mod contienen el mismo código:
#   cuenta tipos, campos y métodos y compara, método por método, la lista de
#   instrucciones con cada referencia puesta por su nombre (el tipo, el método,
#   el campo o el texto al que apunta). No se comparan los números internos
#   (los «tokens»): el compilador los reparte distinto en cada compilación.
#   python3 scripts/compara_dll_v6218.py <a.dll> <b.dll> [informe.txt]
#   Necesita dnfile y dncil (pip install dnfile dncil).
import hashlib
import re
import sys

import dnfile
from dncil.cil.body import CilMethodBody
from dncil.cil.body.reader import CilMethodBodyReaderBase

TABLAS = {0x01: 'TypeRef', 0x02: 'TypeDef', 0x04: 'Field', 0x06: 'MethodDef', 0x0A: 'MemberRef',
          0x1B: 'TypeSpec', 0x2B: 'MethodSpec', 0x11: 'StandAloneSig', 0x2C: 'MethodSpecification'}
SALTO = re.compile(r'^(br|blt|ble|bgt|bge|beq|bne|leave|switch)')


class Lector(CilMethodBodyReaderBase):
    def __init__(self, pe, rva):
        self.pe = pe
        self.pos = pe.get_offset_from_rva(rva)

    def read(self, n):
        datos = self.pe.get_data(self.pe.get_rva_from_offset(self.pos), n)
        self.pos += n
        return datos

    def tell(self):
        return self.pos

    def seek(self, pos):
        self.pos = pos
        return pos


class Nombres:
    """Pone nombre a cada referencia del código compilado."""

    def __init__(self, pe):
        self.pe = pe
        self.t = pe.net.mdtables
        self.dueno_metodo = {}
        self.dueno_campo = {}
        for tipo in self.t.TypeDef.rows:
            nombre_tipo = '%s.%s' % (tipo.TypeNamespace, tipo.TypeName)
            for m in tipo.MethodList:
                self.dueno_metodo[int(m.row_index)] = nombre_tipo
            for c in tipo.FieldList:
                self.dueno_campo[int(c.row_index)] = nombre_tipo
        self.memoria = {}

    def tipo(self, fila):
        try:
            return '%s.%s' % (fila.TypeNamespace, fila.TypeName)
        except Exception:
            return 'TipoEspecial'

    def referencia(self, tabla, fila, numero):
        if tabla == 'MethodDef':
            return 'M %s::%s' % (self.dueno_metodo.get(numero, '?'), fila.Name)
        if tabla in ('TypeDef', 'TypeRef'):
            return 'T %s' % self.tipo(fila)
        if tabla == 'Field':
            return 'F %s::%s' % (self.dueno_campo.get(numero, '?'), fila.Name)
        if tabla == 'MemberRef':
            try:
                clase = fila.Class.row
                dueno = self.tipo(clase) if hasattr(clase, 'TypeName') else 'TipoEspecial'
            except Exception:
                dueno = 'TipoEspecial'
            return 'R %s::%s' % (dueno, fila.Name)
        if tabla == 'MethodSpec':
            try:
                indice = fila.Method
                metodo = indice.row
                nombre = metodo.Name
                if hasattr(metodo, 'Class'):
                    clase = metodo.Class.row
                    dueno = self.tipo(clase) if hasattr(clase, 'TypeName') else 'TipoEspecial'
                else:
                    dueno = self.dueno_metodo.get(int(indice.row_index), '?')
                return 'S %s::%s' % (dueno, nombre)
            except Exception:
                return 'S ?'
        return tabla

    def texto(self, tok):
        clave = (tok.table, tok.rid)
        if clave in self.memoria:
            return self.memoria[clave]
        if tok.table == 0x70:                       # un texto del código
            try:
                res = 'US ' + repr(str(self.pe.net.user_strings.get(tok.rid).value))
            except Exception:
                res = 'US ?'
        else:
            nombre_tabla = TABLAS.get(tok.table)
            if not nombre_tabla or tok.rid < 1 or tok.rid > len(getattr(self.t, nombre_tabla).rows):
                res = 'token %d:%d' % (tok.table, tok.rid)
            else:
                res = self.referencia(nombre_tabla, getattr(self.t, nombre_tabla).rows[tok.rid - 1], tok.rid)
        self.memoria[clave] = res
        return res


def cargar(ruta):
    pe = dnfile.dnPE(ruta)
    nombres = Nombres(pe)
    t = pe.net.mdtables
    metodos = []
    for tipo in t.TypeDef.rows:
        for m in tipo.MethodList:
            fila = m.row
            canonico = None
            if fila.Rva:
                try:
                    instrucciones = []
                    cuerpo = CilMethodBody(Lector(pe, fila.Rva))
                    base = cuerpo.instructions[0].offset if cuerpo.instructions else 0
                    for ins in cuerpo.instructions:
                        nombre_op = ins.opcode.name
                        tok = getattr(ins.operand, 'table', None)
                        if tok is not None:
                            operando = nombres.texto(ins.operand)
                        elif SALTO.match(nombre_op):
                            # el destino de un salto se mide desde el arranque del método: la
                            # posición absoluta dentro del archivo cambia de una compilación a otra
                            if isinstance(ins.operand, int):
                                operando = '→%d' % (ins.operand - base)
                            else:
                                operando = '→' + ','.join(str(o - base) for o in ins.operand)
                        else:
                            operando = repr(ins.operand)
                        instrucciones.append('%s %s' % (nombre_op, operando))
                    canonico_plano = '\n'.join(instrucciones)
                    # las clases que el compilador fabrica para las funciones locales llevan
                    # número de serie (<>c__DisplayClass49_0) y las lambdas también
                    # (b__12_0): cambia de una compilación a otra con el mismo código
                    canonico_plano = re.sub(r'\|\d+_\d+', '|#_#', canonico_plano)          # las funciones locales
                    canonico_plano = re.sub(r'b__\d+_\d+', 'b__#_#', re.sub(r'DisplayClass\d+_', 'DisplayClass#_', canonico_plano))
                    canonico = hashlib.md5(canonico_plano.encode('utf-8', 'replace')).hexdigest()
                except Exception as ex:
                    canonico = 'sin leer (%s)' % type(ex).__name__
            # el nombre completo del tipo y, en los nombres que fabrica el compilador
            # (funciones locales y lambdas), sin el número de serie: cambia de una
            # compilación a otra aunque el código sea el mismo
            clave = '%s.%s::%s' % (tipo.TypeNamespace, tipo.TypeName, re.sub(r'[|_]\d+_', '_#_', str(fila.Name)))
            metodos.append((clave, canonico))
    campos = sorted(str(f.Name) for f in t.Field.rows)
    return metodos, campos, len(t.TypeDef.rows)


def main():
    a, b = sys.argv[1], sys.argv[2]
    salida = open(sys.argv[3], 'w', encoding='utf-8') if len(sys.argv) > 3 else sys.stdout

    def decir(s=''):
        print(s, file=salida)

    ma, ca, ta = cargar(a)
    mb, cb, tb = cargar(b)
    decir('A: %d tipos · %d métodos · %d campos · md5 del archivo %s' % (ta, len(ma), len(ca), hashlib.md5(open(a, 'rb').read()).hexdigest()))
    decir('B: %d tipos · %d métodos · %d campos · md5 del archivo %s' % (tb, len(mb), len(cb), hashlib.md5(open(b, 'rb').read()).hexdigest()))
    decir('campos solo en A: %s' % sorted(set(ca) - set(cb))[:20])
    decir('campos solo en B: %s' % sorted(set(cb) - set(ca))[:20])
    # Los nombres que fabrica el compilador (funciones locales, lambdas, «<>c»,
    # «<>c__DisplayClass») llevan un número de serie que cambia de una compilación
    # a otra y, además, repiten nombre para códigos distintos. Por eso esos no se
    # emparejan por nombre: se cuentan los cuerpos de método iguales, como quien
    # compara dos bolsas de piezas sin mirar la etiqueta de cada una.
    generados_a = sorted(c for n, c in ma if '<' in n and not str(c).startswith('sin leer'))
    generados_b = sorted(c for n, c in mb if '<' in n and not str(c).startswith('sin leer'))
    distintos = []
    dict_b = {}
    for n, c in mb:
        dict_b.setdefault(n, []).append(c)
    usados = {}
    for n, c in ma:
        if '<' in n:
            continue
        lista = dict_b.get(n, [])
        i = usados.get(n, 0)           # con varias copias del mismo nombre (sobrecargas) se emparejan en orden
        usados[n] = i + 1
        if i >= len(lista):
            distintos.append((n, 'solo en A'))
        elif lista[i] != c:
            distintos.append((n, 'código distinto'))
    for n, lista in dict_b.items():
        if '<' not in n and sum(1 for x, _ in ma if x == n) < len(lista):
            distintos.append((n, 'más copias en B'))
    sin_leer_a = [(n, c) for n, c in ma if str(c).startswith('sin leer')]
    sin_cuerpo = sum(1 for _, c in ma if c is None)
    sin_leer_b = [(n, c) for n, c in mb if str(c).startswith('sin leer')]
    decir('métodos con nombre propio: %d en A · %d en B · distintos: %d'
          % (sum(1 for n, _ in ma if '<' not in n), sum(1 for n, _ in mb if '<' not in n), len(distintos)))
    for n, por in distintos[:40]:
        decir('   %s · %s' % (n, por))
    decir('métodos fabricados por el compilador: %d en A · %d en B · bolsas de código iguales: %s'
          % (len(ma) - sum(1 for n, _ in ma if '<' not in n), len(mb) - sum(1 for n, _ in mb if '<' not in n),
             'SÍ' if generados_a == generados_b else 'NO'))
    if generados_a != generados_b:
        falta_en_b = [c for c in generados_a if c not in generados_b][:5]
        falta_en_a = [c for c in generados_b if c not in generados_a][:5]
        decir('   cuerpos que solo están en A: %d · solo en B: %d' % (
            sum(1 for c in generados_a if c not in generados_b), sum(1 for c in generados_b if c not in generados_a)))
    decir('métodos sin código (declarados en otra parte): %d · que no se pudieron leer: %d en A · %d en B'
          % (sin_cuerpo, len(sin_leer_a), len(sin_leer_b)))
    for n, c in (sin_leer_a + sin_leer_b)[:12]:
        decir('   %s · %s' % (n, c))
    cuerpos_a = sorted(c for _, c in ma if c is not None and not str(c).startswith('sin leer'))
    cuerpos_b = sorted(c for _, c in mb if c is not None and not str(c).startswith('sin leer'))
    decir('TODOS los cuerpos de método del ensamblado (sin mirar nombres): %d en A · %d en B · iguales: %s'
          % (len(cuerpos_a), len(cuerpos_b), 'SÍ' if cuerpos_a == cuerpos_b else 'NO'))
    if salida is not sys.stdout:
        salida.close()
        print('informe escrito:', sys.argv[3])


if __name__ == '__main__':
    main()
