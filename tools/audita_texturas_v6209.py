#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# audita_texturas_v6209.py — v6.209 — ¿CADA TEXTURA QUE tMODLOADER CARGA SOLO
# EXISTE DE VERDAD?
#
#   python3 tools/audita_texturas_v6209.py                       (contra el fuente)
#   python3 tools/audita_texturas_v6209.py --tmod build.tmod     (contra el .tmod YA construido)
#
# EL PORQUÉ: en el client.log del usuario había 12 «Asset could not be found»
# porque los ModItem de las armas de la SForja no tenían PNG. tModLoader
# desactiva el mod ENTERO si falta UNA sola de estas texturas — y en un
# servidor dedicado nadie las pide, así que el arnés no las puede cazar.
#
# LO QUE tML PIDE POR SU CUENTA (leído en el fuente de tML 2026.09.3.1,
# patches/tModLoader/Terraria/ModLoader/…):
#   ModItem.cs:130        Texture
#   ModProjectile.cs:96   Texture
#   ModNPC.cs:175         Texture  · y con [AutoloadHead] HeadTexture (Texture + _Head)
#                                   · con [AutoloadBossHead] BossHeadTexture (Texture + _Head_Boss)
#   ModBuff.cs:34         Texture
#   ModDust.cs:37         Texture (vacío = el polvo de vanilla)
#   ModTile.cs:126/145    Texture · y HighlightTexture (Texture + _Highlight) si
#                         TileID.Sets.HasOutlines[Type] es true
#   ModEmoteBubble.cs:38  Texture
# OJO: ModBossBar, ModGore, ModBlockType… heredan de ModTexturedType pero tML
# NO pide su Texture (por eso las dos barras de jefe del mod funcionan sin
# PNG). Una clase parcial se une entera, y la Texture de la clase base se
# resuelve en la clase hija (el nombre es el de la clase que tML carga).
#
# Además revisa cada literal "AethonMod/..." pedido a mano (Request, SoundStyle,
# GetFileBytes, shaders, música) y los sonidos del helper Sonido("X").
# Sale con 1 si falta algo. En modo --tmod comprueba, además, que NINGUNA
# imagen del artefacto pase de 8192 px por lado (la GPU rechaza las mayores).
import os
import re
import struct
import sys
import zlib

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.join(os.path.dirname(AQUI), 'AethonMod')
NOMBRE_MOD = os.path.basename(os.path.normpath(RAIZ))
TIPOS_AUTO = ('ModItem', 'ModProjectile', 'ModNPC', 'ModBuff', 'ModDust', 'ModTile',
              'ModEmoteBubble', 'ModWaterStyle')
MODIFICADORES = r'(?:(?:public|internal|private|protected|static|abstract|sealed|partial|new)\s+)*'
# llamadas que reciben un nombre "AethonMod/..." sin pedir ningún archivo
NO_ES_ASSET = re.compile(r'(LockVanillaMouseScroll|LegacyGameInterfaceLayer|AddLayer|'
                         r'GameInterfaceLayer|GetTextValue|TryFind|Find<|RegisterKeybind|'
                         r'KeybindLoader\.Register|SplitName)\b\s*\([^()]{0,80}$')
TOPE_LADO = 8192
EXTENSIONES_ASSET = ('.png', '.wav', '.ogg', '.mp3', '.fxc', '.xmb', '.json', '.hjson', '.txt')


# ── el lector del .tmod (TmodFile.cs: TMOD · string 7-bit · sha1 20 B ·
#    firma 256 B · int32 largo · Nombre · Versión · int32 nº · entradas) ──
def _cadena(b, p):
    n, salto = 0, 0
    while True:
        x = b[p]
        p += 1
        n |= (x & 0x7F) << salto
        salto += 7
        if not x & 0x80:
            break
    return b[p:p + n].decode('utf-8'), p + n


def leer_tmod(ruta):
    b = open(ruta, 'rb').read()
    assert b[:4] == b'TMOD', 'no es un .tmod'
    version_tml, o = _cadena(b, 4)
    o += 20 + 256
    (ldatos,) = struct.unpack_from('<i', b, o)
    o += 4
    assert o + ldatos == len(b), f'largo de datos {ldatos} != {len(b) - o}'
    nombre, o = _cadena(b, o)
    version, o = _cadena(b, o)
    (n,) = struct.unpack_from('<i', b, o)
    o += 4
    cabeceras = []
    for _ in range(n):
        nom, o = _cadena(b, o)
        largo, lg = struct.unpack_from('<ii', b, o)
        o += 8
        cabeceras.append((nom, largo, lg))
    archivos = {}
    for nom, largo, lg in cabeceras:
        crudo = b[o:o + lg]
        o += lg
        datos = zlib.decompress(crudo, -15) if lg < largo else crudo
        assert len(datos) == largo, f'{nom}: {len(datos)} != {largo}'
        archivos[nom] = datos
    return {'nombre': nombre, 'version': version, 'tml': version_tml, 'archivos': archivos}


class Nombres:
    """Los assets disponibles: los archivos del fuente o las entradas del .tmod."""

    def __init__(self, tmod=None):
        self.stems = set()          # rutas sin extensión, relativas a la raíz del mod
        self.desde = 'el fuente ' + RAIZ
        if tmod:
            a = leer_tmod(tmod)
            self.info_tmod = a
            for nombre in a['archivos']:
                self.stems.add(nombre.rsplit('.', 1)[0] if '.' in nombre else nombre)
            self.desde = f"el .tmod ({a['nombre']} v{a['version']}, {len(a['archivos'])} archivos)"
        else:
            self.info_tmod = None
            # solo lo que tML empaqueta: un Foo.cs sin Foo.png NO cuenta como textura
            for carpeta, _, ficheros in os.walk(RAIZ):
                if os.sep + 'obj' in carpeta or os.sep + 'bin' in carpeta:
                    continue
                for f in ficheros:
                    if f.lower().endswith(EXTENSIONES_ASSET):
                        self.stems.add(os.path.relpath(os.path.join(carpeta, f), RAIZ).replace(os.sep, '/')
                                       .rsplit('.', 1)[0])

    def existe(self, rel):
        return rel in self.stems

    def alguno(self, prefijo):
        return any(s.startswith(prefijo) for s in self.stems)


def limpiar(texto, vaciar_cadenas=False):
    """Misma longitud carácter a carácter: los comentarios pasan a espacios y,
    si se pide, también el contenido de las cadenas (para mirar la estructura)."""
    out = list(texto)
    n = len(texto)

    def blanco(a, b):
        for k in range(a, min(b, n)):
            if out[k] != '\n':
                out[k] = ' '

    i = 0
    while i < n:
        if texto.startswith('//', i):
            fin = texto.find('\n', i)
            fin = n if fin < 0 else fin
            blanco(i, fin)
            i = fin
            continue
        if texto.startswith('/*', i):
            fin = texto.find('*/', i + 2)
            fin = n if fin < 0 else fin + 2
            blanco(i, fin)
            i = fin
            continue
        c = texto[i]
        if c in '"\'':
            j = i + 2 if c == '"' and texto.startswith('@"', i) else i + 1
            fin_cad = j if j != i + 1 else None
            while j < n and (texto[j] != c or fin_cad is not None):
                if fin_cad is not None:                      # cadena textual @"…"
                    if texto.startswith('""', j):
                        j += 2
                        continue
                    break
                if texto[j] == '\\':
                    j += 1
                j += 1
            fin = min(n, j + 1)
            blanco(i + 1, fin - 1) if c == '"' and vaciar_cadenas else (
                blanco(i, fin) if c == "'" and vaciar_cadenas else None)
            i = fin
            continue
        i += 1
    return ''.join(out)


def fin_de_bloque(texto, i):
    """El índice del '}' que cierra el '{' de la posición i (texto sin cadenas)."""
    prof = 0
    n = len(texto)
    while i < n:
        c = texto[i]
        if c == '{':
            prof += 1
        elif c == '}':
            prof -= 1
            if prof == 0:
                return i
        i += 1
    return n - 1


CLASE = re.compile(r'\b(' + MODIFICADORES + r'class)\s+(\w+)([^{;]*)\{')
LITERAL = re.compile(r'"((?:[^"\\]|\\.)*)"')


def leer_clases():
    """Todas las clases del mod: las parciales se unen en un solo registro."""
    clases = {}
    for carpeta, _, ficheros in os.walk(RAIZ):
        if os.sep + 'obj' in carpeta or os.sep + 'bin' in carpeta:
            continue
        for f in sorted(ficheros):
            if not f.endswith('.cs'):
                continue
            ruta = os.path.join(carpeta, f)
            bruto = open(ruta, encoding='utf-8-sig', errors='replace').read()
            limpio = limpiar(bruto)
            estruc = limpiar(bruto, vaciar_cadenas=True)
            for m in CLASE.finditer(estruc):
                nombre = m.group(2)
                fin = fin_de_bloque(estruc, m.end() - 1)
                ns = re.findall(r'namespace\s+([\w\.]+)', estruc[:m.start()])
                anteriores = [estruc.rfind(x, 0, m.start()) for x in ';{}']
                attrs = estruc[max(anteriores) + 1:m.start()]
                herencia = re.search(r':\s*(.*?)(?:\bwhere\b|$)', m.group(3), re.S)
                bases, prof, actual = [], 0, ''
                for ch in (herencia.group(1) if herencia else ''):
                    if ch == '<':
                        prof += 1
                    elif ch == '>':
                        prof -= 1
                    elif ch == ',' and prof == 0:
                        bases.append(actual)
                        actual = ''
                        continue
                    actual += ch
                if actual.strip():
                    bases.append(actual)
                bases = [b.strip().split('.')[-1].split('<')[0].strip() for b in bases]
                bases = [b for b in bases if b and b not in ('where',)]
                c = clases.setdefault(nombre, {
                    'bases': bases, 'cuerpo': '', 'estruc': '', 'attrs': '', 'ns': ns[-1] if ns else '',
                    'archivo': os.path.relpath(ruta, RAIZ), 'abstracta': 'abstract' in m.group(1).split(),
                    'autoload_off': False})
                # la clase más derivada manda: sus bases son las que cuentan
                if bases:
                    c['bases'] = bases
                c['autoload_off'] = c['autoload_off'] or bool(re.search(r'Autoload\s*\(\s*false\s*\)', attrs))
                c['attrs'] += attrs if not c['attrs'] or attrs not in c['attrs'] else ''
                c['cuerpo'] += limpio[m.end():fin] + '\n'
                c['estruc'] += estruc[m.end():fin] + '\n'
    return clases


def main(argv):
    tmod = argv[argv.index('--tmod') + 1] if '--tmod' in argv else None
    nombres = Nombres(tmod)
    clases = leer_clases()
    fallos = []
    textos = {}

    def cadena(nombre):
        """La clase y sus bases del mod, de la más derivada hacia arriba."""
        out, vistas = [], set()
        while nombre and nombre in clases and nombre not in vistas:
            vistas.add(nombre)
            out.append(nombre)
            nombre = next((b for b in clases[nombre]['bases'] if b in clases), None)
        return out

    def tipo_tml(nombre, vistas=None):
        vistas = vistas or set()
        if nombre not in clases or nombre in vistas:
            return None
        vistas.add(nombre)
        c = clases[nombre]
        for b in c['bases']:
            if b in TIPOS_AUTO:
                return b
            t = tipo_tml(b, vistas)
            if t:
                return t
        return None

    def por_defecto(nombre):
        c = clases[nombre]
        # el namespace YA empieza por el nombre del mod (AethonMod.Content.…)
        return f"{c['ns'].replace('.', '/')}/{nombre}" if c['ns'] else f'{NOMBRE_MOD}/{nombre}'

    def valor_ident(ident, clase):
        """El literal de una propiedad o constante string, en la clase o en sus bases."""
        for c in cadena(clase):
            m = re.search(r'\b' + re.escape(ident) + r'\s*=>\s*"([^"]+)"', clases[c]['cuerpo'])
            if m:
                return m.group(1)
            m = re.search(r'\bconst\s+string\s+' + re.escape(ident) + r'\s*=\s*"([^"]+)"', clases[c]['cuerpo'])
            if m:
                return m.group(1)
        return None

    def evaluar(expr, clase):
        """El valor de una expresión string hecha de literales, constantes y
        propiedades con literal. None si depende de algo que no se puede saber."""
        m = re.fullmatch(r'base\.Texture\s*\+\s*"([^"]*)"', expr)
        if m:
            bases = cadena(clase)[1:]
            return textura_de(bases[0])[0] + m.group(1) if bases else None
        partes = []
        for lit, ident in re.findall(r'"([^"]*)"|([A-Za-z_]\w*)', expr):
            if lit:
                partes.append(lit)
                continue
            v = valor_ident(ident, clase)
            if v is None:
                return None
            partes.append(v)
        return ''.join(partes) if partes else None

    def textura_de(nombre, vistas=None):
        """(ruta, cómo). 'variable' cuando no se puede saber leyendo el fuente.
        La Texture se busca en la clase y, si no la define, en sus bases —
        pero evaluada con las propiedades de la clase hija."""
        vistas = vistas or set()
        if nombre in vistas:
            return None, 'bucle'
        vistas.add(nombre)
        for c in cadena(nombre):
            m = re.search(r'override\s+string\s+Texture\s*=>\s*([^;]+);', clases[c]['cuerpo'])
            if not m:
                continue
            expr = m.group(1).strip()
            if re.fullmatch(r'base\.Texture\s*\+\s*"[^"]*"', expr):
                pass
            v = evaluar(expr, nombre)
            if v is None:
                return expr, 'variable'
            return v, ('literal' if c == nombre else 'heredada')
        return por_defecto(nombre), 'namespace+clase'

    def resolver(nombre, prop, por_defecto_ruta):
        """El valor de `override string prop => …` en la cadena, o el nombre por defecto."""
        for c in cadena(nombre):
            m = re.search(r'override\s+string\s+' + prop + r'\s*=>\s*([^;]+);', clases[c]['cuerpo'])
            if m:
                v = evaluar(m.group(1).strip(), nombre)
                return (v, True) if v is not None else (m.group(1).strip(), False)
        return por_defecto_ruta, True

    # ── 1) lo que tML carga solo ──────────────────────────────────────
    revisadas, variables, heredadas, por_tipo = 0, [], 0, {}
    cabeceras, resaltados = [], []
    for nombre, c in sorted(clases.items()):
        if c['abstracta'] or c['autoload_off']:
            continue
        tipo = tipo_tml(nombre)
        if not tipo:
            continue
        revisadas += 1
        por_tipo[tipo] = por_tipo.get(tipo, 0) + 1
        ruta, como = textura_de(nombre)
        if como == 'variable':
            variables.append((c['archivo'], nombre, tipo, ruta))
            continue
        if tipo == 'ModDust' and ruta == '':
            continue
        if como == 'heredada':
            heredadas += 1
        donde = c['archivo']
        if not ruta.startswith(NOMBRE_MOD + '/'):
            fallos.append(f'{donde}: {nombre} ({tipo}) pide una textura fuera del mod: {ruta}')
            continue
        if not nombres.existe(ruta[len(NOMBRE_MOD) + 1:]):
            fallos.append(f'{donde}: {nombre} ({tipo}) → falta {ruta}.png')
        if tipo == 'ModNPC':
            for atributo, prop, sufijo in (('[AutoloadHead]', 'HeadTexture', '_Head'),
                                           ('[AutoloadBossHead]', 'BossHeadTexture', '_Head_Boss')):
                if atributo in c['attrs']:
                    r, resuelta = resolver(nombre, prop, ruta + sufijo)
                    cabeceras.append((nombre, r, resuelta))
                    if resuelta and not nombres.existe(r[len(NOMBRE_MOD) + 1:]):
                        fallos.append(f'{donde}: {nombre} lleva {atributo} → falta {r}.png')
        if tipo == 'ModTile':
            # HasOutlines[Type] dentro del tile, o TileType<Clase>() en cualquier sitio
            if re.search(r'HasOutlines\[Type\]\s*=\s*true', c['estruc']) or any(
                    re.search(r'HasOutlines\[(?:ModContent\.)?TileType<' + re.escape(nombre) + r'>\(\)\]\s*=\s*true', t)
                    for t in textos.values()):
                r, resuelta = resolver(nombre, 'HighlightTexture', ruta + '_Highlight')
                resaltados.append((nombre, r))
                if resuelta and not nombres.existe(r[len(NOMBRE_MOD) + 1:]):
                    fallos.append(f'{donde}: {nombre} tiene contorno → falta {r}.png')

    # ── 2) lo que el código pide a mano ───────────────────────────────
    textos = {os.path.relpath(os.path.join(carpeta, f), RAIZ): limpiar(
        open(os.path.join(carpeta, f), encoding='utf-8-sig', errors='replace').read())
        for carpeta, _, ficheros in os.walk(RAIZ) if os.sep + 'obj' not in carpeta and os.sep + 'bin' not in carpeta
        for f in sorted(ficheros) if f.endswith('.cs')}
    pedidos, prefijos = 0, []
    for archivo, texto in sorted(textos.items()):
        for m in LITERAL.finditer(texto):
            s = m.group(1)
            if not s.startswith(NOMBRE_MOD + '/'):
                continue
            if NO_ES_ASSET.search(texto[max(0, m.start() - 120):m.start()]):
                continue
            pedidos += 1
            rel = s[len(NOMBRE_MOD) + 1:]
            if nombres.existe(rel):
                continue
            # ¿el código lo completa después? ("…/SuspiroDisparo" + "1", $"…/{nombre}")
            prefijo = rel.split('{')[0]
            if (prefijo.endswith('/') and nombres.alguno(prefijo)) or nombres.alguno(prefijo):
                prefijos.append((archivo, s))
                continue
            fallos.append(f'{archivo}: se pide a mano «{s}» y ningún archivo empieza así')
        # los sonidos del helper del mod: Sonido("Nombre") → Content/Sounds/Nombre
        for m in re.finditer(r'\bSonido\(\s*"([^"]+)"', texto):
            pedidos += 1
            if not nombres.existe('Content/Sounds/' + m.group(1)):
                fallos.append(f'{archivo}: el sonido Content/Sounds/{m.group(1)} no existe')

    # ── 3) el artefacto: ninguna imagen pasa del tope de lado ─────────
    lado_max, gigantes, mb = 0, [], 0
    if nombres.info_tmod:
        for k, v in sorted(nombres.info_tmod['archivos'].items()):
            if not k.endswith('.rawimg') or len(v) < 12:
                continue
            version, w, h = struct.unpack_from('<iii', v, 0)
            lado_max = max(lado_max, w, h)
            mb += w * h * 4 / 1e6
            if max(w, h) > TOPE_LADO:
                gigantes.append(f'{k}: {w}×{h}')
        for g in gigantes:
            fallos.append(f'el .tmod trae una imagen que la GPU va a rechazar: {g}')

    print(f'=== AUDITORÍA DE TEXTURAS v6.209 — contra {nombres.desde} ===')
    print(f'  clases que tML carga solas: {revisadas} '
          f'({", ".join(f"{k} {v}" for k, v in sorted(por_tipo.items(), key=lambda x: -x[1]))})')
    print(f'  · con el nombre por defecto o literal: {revisadas - len(variables) - heredadas}')
    print(f'  · con la Texture heredada de su clase base: {heredadas}')
    print(f'  · con nombre variable (imposible de saber leyendo): {len(variables)}')
    for v in variables:
        print(f'      ? {v[0]}: {v[1]} ({v[2]}) → {v[3]}')
    print(f'  · cabezas de NPC por convención: {len(cabeceras)} · resaltados de tile: {len(resaltados)}')
    for n, r, ok in cabeceras:
        print(f'      {n} → {r}')
    print(f'  pedidos a mano (texturas, sonidos, música, shaders): {pedidos} '
          f'· de ellos por prefijo + variable: {len(prefijos)}')
    if nombres.info_tmod:
        print(f'  imágenes del .tmod: {mb:.1f} MB descomprimidas · lado máximo {lado_max} px '
              f'(tope {TOPE_LADO}) · gigantes: {len(gigantes)}')
    print(f'  FALLOS: {len(fallos)}')
    for f in fallos:
        print('  ✗', f)
    return 1 if fallos else 0


if __name__ == '__main__':
    sys.exit(main(sys.argv))
