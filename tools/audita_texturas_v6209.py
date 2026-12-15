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
# LAS MONTURAS (v6.214): tampoco se pide «{Texture}.png»; el juego dibuja el
# cuerpo con «{Texture}_Back» (tira vertical de totalFrames frames) y corta
# cada frame con MountData.textureWidth / textureHeight. La sección 1b) las
# revisa: el archivo, sus medidas y playerYOffsets.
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


def fin_de_llamada(texto, apertura):
    """El índice del ')' que cierra la llamada cuyo '(' está en la posición
    `apertura` (el texto ya viene sin comentarios)."""
    prof = 0
    n = len(texto)
    while apertura < n:
        c = texto[apertura]
        if c == '(':
            prof += 1
        elif c == ')':
            prof -= 1
            if prof == 0:
                return apertura
        apertura += 1
    return n - 1


# v6.228 — el modo diferido de ModContent.Request: AsyncLoad, o su número (2)
# escrito con una conversión.
DIFERIDO = re.compile(r'AssetRequestMode\.AsyncLoad\b'
                      r'|\(\s*(?:ReLogic\.Content\.)?AssetRequestMode\s*\)\s*2\b')
PEDIDO = re.compile(r'\bRequest\s*<[^>]+>\s*\(')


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

    # ── 1b) LAS MONTURAS (v6.214) ──────────────────────────────────────
    # El juego dibuja el cuerpo de una montura con el archivo «{Texture}_Back»
    # — NO con «{Texture}» — y corta cada frame como Rectangle(0, alto/
    # totalFrames · frame, ancho, alto/totalFrames) con el ancho y el alto
    # que la montura declara en MountData (Mount.Draw del tML 2026.10.3.1).
    # Y lee playerYOffsets[frame] en cuanto el frame es menor que
    # totalFrames: si el arreglo es más corto — o nació ANTES de que
    # totalFrames valiera algo y quedó de largo 0 — MONTAR CIERRA EL JUEGO
    # (IndexOutOfRange: el client.log del usuario con la v6.213).
    # La Texture de una montura NO la pide el juego: por eso las monturas no
    # entran en la cuenta de arriba (allí «faltaría» {Texture}.png) y se
    # revisan aquí enteras.
    monturas = 0

    def es_montura(nombre, vistas=None):
        vistas = vistas or set()
        if nombre not in clases or nombre in vistas:
            return False
        vistas.add(nombre)
        return 'ModMount' in clases[nombre]['bases'] or any(es_montura(b, vistas) for b in clases[nombre]['bases'])

    def medidas(rel):
        """(ancho, alto) de una imagen del artefacto o del fuente; (None, None) si no se puede."""
        try:
            if nombres.info_tmod:
                crudo = nombres.info_tmod['archivos'].get(rel + '.rawimg')
                if crudo is None or len(crudo) < 12:
                    return None, None
                return struct.unpack_from('<ii', crudo, 4)
            from PIL import Image
            with Image.open(os.path.join(RAIZ, rel + '.png')) as im:
                return im.size
        except Exception:
            return None, None

    def evaluar_entero(expr, vals, vistas=None):
        """Una expresión de enteros hecha solo de números, constantes ya
        conocidas, otros MountData.campo y + − * / ( ). None si hay algo
        que no se puede saber leyendo."""
        texto = expr.strip()
        vistas = vistas or set()

        def otro(m):
            campo = m.group(1)
            if campo in vistas:
                return 'x'   # un campo que se define con él mismo
            v, _ = dato(campo, vistas | {campo})
            return 'x' if v is None else str(v)

        texto = re.sub(r'\bMountData\s*\.\s*(\w+)', otro, texto)
        if not texto or not re.fullmatch(r'[\w\s+\-*/()%]+', texto):
            return None
        if any(i not in vals for i in set(re.findall(r'[A-Za-z_]\w*', texto))):
            return None
        texto = re.sub(r'[A-Za-z_]\w*', lambda m: str(vals[m.group(0)]), texto)
        try:
            return int(eval(texto, {'__builtins__': {}}, {}))   # ya solo quedan dígitos y operadores
        except Exception:
            return None

    for nombre, c in sorted(clases.items()):
        if c['abstracta'] or c['autoload_off'] or not es_montura(nombre):
            continue
        monturas += 1
        donde, cuerpo = c['archivo'], c['estruc']
        # las constantes int de la clase (ANCHO_FRAME, ALTO_FRAME…)
        vals = {}
        for m in re.finditer(r'\bconst\s+int\s+(\w+)\s*=\s*([^;]+);', cuerpo):
            v = evaluar_entero(m.group(2), vals)
            if v is not None:
                vals[m.group(1)] = v

        def dato(campo, vistas=None):
            m = re.search(r'\bMountData\s*\.\s*' + campo + r'\s*=\s*([^;]+);', cuerpo)
            return (evaluar_entero(m.group(1), vals, vistas), m.start()) if m else (None, -1)


        total, _ = dato('totalFrames')
        ancho, _ = dato('textureWidth')
        alto, _ = dato('textureHeight')
        for campo, valor in (('totalFrames', total), ('textureWidth', ancho), ('textureHeight', alto)):
            if valor is None:
                fallos.append(f'{donde}: {nombre} (ModMount) no declara MountData.{campo} con un número que se '
                              f'pueda leer (el juego corta el frame del cuerpo con esos tres números)')
        # LA PIEL: {Texture}_Back, y sus medidas = las declaradas
        ruta, como = textura_de(nombre)
        if como != 'variable':
            if not ruta.startswith(NOMBRE_MOD + '/'):
                fallos.append(f'{donde}: {nombre} (ModMount) pide una textura fuera del mod: {ruta}')
            elif not nombres.existe(ruta[len(NOMBRE_MOD) + 1:] + '_Back'):
                fallos.append(f'{donde}: {nombre} (ModMount) → falta {ruta}_Back.png (el juego dibuja el cuerpo con '
                              f'«{{Texture}}_Back», no con «{{Texture}}»: sin ese archivo la montura es invisible)')
            else:
                w, h = medidas(ruta[len(NOMBRE_MOD) + 1:] + '_Back')
                if ancho is not None and alto is not None and (w, h) != (None, None) and (w, h) != (ancho, alto):
                    fallos.append(f'{donde}: {nombre} (ModMount) → {ruta}_Back.png mide {w}×{h}, pero MountData.'
                                  f'textureWidth/textureHeight declaran {ancho}×{alto} (el juego corta cada frame '
                                  f'con esos números: deben coincidir)')
                if total and h and h % total:
                    fallos.append(f'{donde}: {nombre} (ModMount) → {ruta}_Back.png mide {h} px de alto, que no se '
                                  f'divide en {total} frames')
        # EL ARREGLO DEL JINETE: playerYOffsets, de largo ≥ totalFrames
        m_off = re.search(r'\bMountData\s*\.\s*playerYOffsets\s*=\s*new\s+int\s*\[([^\]]*)\]', cuerpo)
        if not m_off:
            fallos.append(f'{donde}: {nombre} (ModMount) no crea MountData.playerYOffsets → el juego muere '
                          f'(NullReference) en cuanto el jugador monta')
        else:
            # «new int[MountData.totalFrames]»: vale SOLO si totalFrames ya
            # tenía su valor MÁS ARRIBA en el método (la v6.213 lo creó antes:
            # el arreglo quedó de largo 0 y montar cerró el juego)
            _, puesto = dato('totalFrames')
            if 'totalFrames' in m_off.group(1) and not 0 <= puesto < m_off.start():
                fallos.append(f'{donde}: {nombre} (ModMount) crea playerYOffsets con MountData.totalFrames ANTES '
                              f'de darle valor a totalFrames → queda de largo 0 → el juego muere (IndexOutOfRange) '
                              f'al montar (el error de la v6.213)')
            largo = evaluar_entero(m_off.group(1), vals)
            if largo is not None and total is not None and largo < total:
                fallos.append(f'{donde}: {nombre} (ModMount) → playerYOffsets mide {largo} y hay {total} frames → '
                              f'el juego muere (IndexOutOfRange) al montar')

    # ── 2) lo que el código pide a mano ───────────────────────────────
    textos = {os.path.relpath(os.path.join(carpeta, f), RAIZ): limpiar(
        open(os.path.join(carpeta, f), encoding='utf-8-sig', errors='replace').read())
        for carpeta, _, ficheros in os.walk(RAIZ) if os.sep + 'obj' not in carpeta and os.sep + 'bin' not in carpeta
        for f in sorted(ficheros) if f.endswith('.cs')}
    pedidos, prefijos, diferidos = 0, [], []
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
        # v6.228 — una petición EN DIFERIDO no puede leerse con .Value en la
        # misma sentencia: Asset<T>.Value entrega, hasta que termina la carga
        # de segundo plano, el marcador TRANSPARENTE de 1x1 (ReLogic.Content).
        # El cubo del Metrónomo Tardío guardó ese marcador toda la sesión
        # (telemetría «texturas=1x1/1x1/1x1/1x1») y solo se veía el resplandor.
        # Vale ImmediateLoad, o guardar el Asset y mirar IsLoaded antes de .Value.
        for m in PEDIDO.finditer(texto):
            cierre = fin_de_llamada(texto, m.end() - 1)
            fin = texto.find(';', cierre)
            resto = texto[cierre + 1:fin if fin >= 0 else len(texto)]
            if DIFERIDO.search(texto[m.start():cierre]) and '.Value' in resto:
                diferidos.append(f'{archivo}:{texto.count(chr(10), 0, m.start()) + 1}')
    for d in diferidos:
        fallos.append(f'{d}: petición en diferido (AsyncLoad) leída con .Value en la misma sentencia: '
                      f'se queda guardado el marcador transparente de 1x1; use ImmediateLoad, '
                      f'o guarde el Asset y mire IsLoaded antes de leer .Value')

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
    print(f'  · monturas (v6.214): {monturas} — cuerpo «{{Texture}}_Back», sus medidas contra MountData, '
          f'y playerYOffsets de largo ≥ totalFrames')
    print(f'  pedidos a mano (texturas, sonidos, música, shaders): {pedidos} '
          f'· de ellos por prefijo + variable: {len(prefijos)}')
    print(f'  · pedidos en diferido (AsyncLoad) leídos con .Value en la misma sentencia (v6.228): {len(diferidos)}')
    if nombres.info_tmod:
        print(f'  imágenes del .tmod: {mb:.1f} MB descomprimidas · lado máximo {lado_max} px '
              f'(tope {TOPE_LADO}) · gigantes: {len(gigantes)}')
    print(f'  FALLOS: {len(fallos)}')
    for f in fallos:
        print('  ✗', f)
    return 1 if fallos else 0


if __name__ == '__main__':
    sys.exit(main(sys.argv))
