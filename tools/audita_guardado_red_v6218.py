#!/usr/bin/env python3
# audita_guardado_red_v6218.py — v6.218 — COMPARA LO QUE SE ESCRIBE CON LO QUE SE LEE
#   en las tres fronteras del mod donde los datos salen de la memoria:
#     1) el guardado (TagCompound): claves que se leen y nadie escribe (la carga
#        truena si falta la clave) y claves que se escriben y nadie lee;
#     2) las claves que solo se escriben dentro de un «if» pero se leen sin
#        mirar si existen (partidas viejas o casos no previstos);
#     3) los paquetes de EcoRed: cuántos valores escribe cada mensaje y cuántos
#        lee su receptor (deben cuadrar; los que llevan destinatario, uno más).
#   Solo lectura.  python3 scripts/audita_guardado_red_v6218.py [carpeta_del_mod] [informe.txt]
import pathlib
import re
import sys

RAIZ = pathlib.Path(sys.argv[1] if len(sys.argv) > 1 else '/home/z/my-project/mod/Aethon-Mod-Terraria/AethonMod')
salida = open(sys.argv[2], 'w', encoding='utf-8') if len(sys.argv) > 2 else sys.stdout

CLAVE_ESCRITA = re.compile(r'\[\s*"([^"]+)"\s*\]\s*=(?!=)|\.\s*Add\s*\(\s*"([^"]+)"')
CLAVE_LEIDA = re.compile(r'\.\s*(Get\w*|ContainsKey)\s*(?:<[^()]*>)?\s*\(\s*"([^"]+)"|\btag\s*\[\s*"([^"]+)"\s*\]')
METODO = re.compile(r'\b(?:void|bool|int|TagCompound|Item|Player)\s+(\w+)\s*\(([^)]*)\)\s*(?:\where\b[^{;]*)?\{')
CONDICIONAL = ('if', 'switch')
IGNORAR_BLOQUE = ('try', 'else', 'foreach', 'for', 'using', 'lock', 'checked', 'unchecked', 'do', 'while', 'catch', 'fixed')


def sin_comentarios(t):
    """Quita los comentarios y deja las cadenas intactas (conserva los saltos de línea)."""
    out = []
    i = 0
    n = len(t)
    while i < n:
        c = t[i]
        if c == '"':
            j = i + 1
            while j < n and t[j] != '"':
                if t[j] == '\\':
                    j += 1
                j += 1
            out.append(t[i:j + 1])
            i = j + 1
        elif t.startswith('//', i):
            j = t.find('\n', i)
            j = n if j < 0 else j
            i = j
        elif t.startswith('/*', i):
            j = t.find('*/', i + 2)
            j = n if j < 0 else j + 2
            out.append('\n' * t[i:j].count('\n'))
            i = j
        else:
            out.append(c)
            i += 1
    return ''.join(out)


def bloques(cuerpo):
    """Para cada posición de apertura «{» del cuerpo dice qué palabra la gobierna
    (if, else, foreach, try…) y dónde cierra. Sirve para saber si una escritura
    está dentro de un «if»."""
    pila = []
    res = []
    for i, c in enumerate(cuerpo):
        if c == '{':
            k = i - 1
            while k >= 0 and cuerpo[k].isspace():
                k -= 1
            palabra = ''
            if k >= 0 and cuerpo[k] == ')':
                nivel = 0
                while k >= 0:
                    if cuerpo[k] == ')':
                        nivel += 1
                    elif cuerpo[k] == '(':
                        nivel -= 1
                        if nivel == 0:
                            break
                    k -= 1
                k -= 1
                while k >= 0 and cuerpo[k].isspace():
                    k -= 1
                fin = k + 1
                while k >= 0 and (cuerpo[k].isalnum() or cuerpo[k] == '_'):
                    k -= 1
                palabra = cuerpo[k + 1:fin]
            pila.append(palabra)
            res.append((i, palabra, len(pila) - 1))
        elif c == '}':
            if pila:
                pila.pop()
    return res


def dentro_de_condicional(cuerpo, aperturas, pos):
    """¿La posición está dentro de algún bloque «if»/«switch» (y no de un try)?"""
    nivel = 0
    for i, palabra, prof in aperturas:
        if i > pos:
            break
        if i < pos:
            nivel = prof + 1
    # nivel: cuántos bloques abiertos hay en pos; se cuentan los condicionales
    abiertos = []
    cierre = {}
    pila = []
    for i, c in enumerate(cuerpo):
        if c == '{':
            pila.append(i)
        elif c == '}' and pila:
            cierre[pila.pop()] = i
    for i, palabra, prof in aperturas:
        if i < pos < cierre.get(i, -1) and palabra in CONDICIONAL:
            abiertos.append(palabra)
    return abiertos


def guarda_cerca(lineas, num_linea):
    """¿Hay un ContainsKey con esa misma clave en la línea o en las 2 anteriores?"""
    return any('ContainsKey' in lineas[k] for k in range(max(0, num_linea - 2), num_linea + 1))


def linea_de(texto, pos):
    return texto.count('\n', 0, pos)


total_clases = 0
sin_pareja = []
leidas_sin_escritor = []
escritas_sin_lector = []
condicionales = []
for ruta in sorted(RAIZ.rglob('*.cs')):
    bruto = ruta.read_text(encoding='utf-8', errors='replace')
    t = sin_comentarios(bruto)
    rel = str(ruta.relative_to(RAIZ))
    escritas = {}      # clave -> [(pos, condicional)]
    leidas = {}        # clave -> [(pos, guardada)]
    for m in METODO.finditer(t):
        nombre, parametros, ini = m.group(1), m.group(2), m.end() - 1
        if 'TagCompound' not in parametros or not (nombre.startswith('Save') or nombre.startswith('Load')):
            continue
        aperturas = bloques(t[ini:])
        fin = ini + (aperturas[-1][2] if False else 0)
        # el cuerpo: desde la llave de apertura hasta su pareja
        pila = 0
        for k in range(ini, len(t)):
            if t[k] == '{':
                pila += 1
            elif t[k] == '}':
                pila -= 1
                if pila == 0:
                    fin = k
                    break
        cuerpo = t[ini:fin + 1]
        aperturas = bloques(cuerpo)
        for x in CLAVE_ESCRITA.finditer(cuerpo):
            clave = x.group(1) or x.group(2)
            if nombre.startswith('Save'):
                escritas.setdefault(clave, []).append(dentro_de_condicional(cuerpo, aperturas, x.start()))
        for x in CLAVE_LEIDA.finditer(cuerpo):
            clave = x.group(2) or x.group(3)
            if nombre.startswith('Load'):
                leidas.setdefault(clave, []).append(x.start())
    if not escritas and not leidas:
        continue
    total_clases += 1
    for clave in sorted(leidas):
        if clave not in escritas:
            leidas_sin_escritor.append('%s · «%s»' % (rel, clave))
    for clave in sorted(escritas):
        if clave not in leidas:
            escritas_sin_lector.append('%s · «%s»' % (rel, clave))
        if any(escritas[clave]) and clave in leidas:
            # ¿alguna lectura sin ContainsKey encima?
            lineas = t.splitlines()
            sin_guarda = [p for p in leidas[clave] if not guarda_cerca(lineas, t.count('\n', 0, p))]
            if sin_guarda:
                condicionales.append('%s · «%s» (se escribe solo a veces; %d lectura sin ContainsKey)'
                                     % (rel, clave, len(sin_guarda)))


def decir(s=''):
    print(s, file=salida)


decir('CLASES CON GUARDADO Y/O CARGA (TagCompound): %d' % total_clases)
decir('')
decir('── 1) CLAVES QUE SE LEEN Y NINGÚN MÉTODO DE SU ARCHIVO ESCRIBE: %d' % len(leidas_sin_escritor))
for x in leidas_sin_escritor:
    decir('   ' + x)
decir('')
decir('── 2) CLAVES QUE SE ESCRIBEN Y NADIE LEE: %d' % len(escritas_sin_lector))
for x in escritas_sin_lector:
    decir('   ' + x)
decir('')
decir('── 3) CLAVES ESCRITAS SOLO DENTRO DE UN «IF» Y LEÍDAS SIN MIRAR SI EXISTEN: %d' % len(condicionales))
for x in condicionales:
    decir('   ' + x)

# ---- 4) los paquetes de EcoRed -------------------------------------------
E = RAIZ / 'Content/Systems/EcoRed.cs'
if E.exists():
    t = sin_comentarios(E.read_text(encoding='utf-8', errors='replace'))
    escribir = re.compile(r'\b(\w+)\.Write\(\s*(EcoRed\.)?(Msg\w+)\s*\)')
    leer = re.compile(r'\breader\.Read\w*\(')
    escritos = {}

    def fin_de_bloque(pos):
        """Sigue hasta la llave que cierra el bloque donde está pos."""
        nivel = 0
        for k in range(pos, len(t)):
            if t[k] == '{':
                nivel += 1
            elif t[k] == '}':
                if nivel == 0:
                    return k
                nivel -= 1
        return len(t)

    for m in escribir.finditer(t):
        fin = fin_de_bloque(m.start())
        cuantos = len(re.findall(r'\b\w+\.Write\(', t[m.start():fin]))
        escritos.setdefault(m.group(3), []).append((cuantos - 1, linea_de(t, m.start()) + 1))
    leidos = {}
    for m in re.finditer(r'case\s+(?:EcoRed\.)?(Msg\w+)\s*:', t):
        fin = fin_de_bloque(m.start())
        # el «case» termina en el siguiente «case» o en la llave del switch
        siguiente = re.compile(r'\bcase\s+(?:EcoRed\.)?Msg\w+\s*:').search(t, m.end(), fin)
        fin2 = siguiente.start() if siguiente else fin
        leidos.setdefault(m.group(1), []).append((len(leer.findall(t[m.end():fin2])), linea_de(t, m.start()) + 1))
    for m in re.finditer(r'tipo\s*==\s*(Msg\w+)\s*\)\s*\{', t):
        fin = fin_de_bloque(m.end() - 1)
        leidos.setdefault(m.group(1), []).append((len(leer.findall(t[m.end():fin])), linea_de(t, m.start()) + 1))
    decir('')
    decir('── 4) PAQUETES DE EcoRed: VALORES ESCRITOS (sin contar el tipo) FRENTE A LOS LEÍDOS')
    for tipo in sorted(set(escritos) | set(leidos)):
        e = escritos.get(tipo, [])
        l = leidos.get(tipo, [])
        decir('   %-22s escritos %s (línea %s) · leídos %s (línea %s)' % (
            tipo, [x[0] for x in e], [x[1] for x in e], [x[0] for x in l], [x[1] for x in l]))
if salida is not sys.stdout:
    salida.close()
    print('informe escrito:', sys.argv[2])
