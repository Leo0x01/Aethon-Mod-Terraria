#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""v6.97.1 — EL GUARDIÁN DE LAS TEXTURAS COMPLETAS.

LA LECCIÓN (v6.87 → v6.97): el servidor headless NO carga texturas — solo
el CLIENTE las exige. Dos versiones ya salieron con clases ModItem /
ModProjectile cuya textura PNG nunca entró al .tmod y el mod entero se
desactivó en la máquina del usuario («Disabling Mod: AethonMod»).

ESTE GUARDIÁN cierra la clase de bug PARA SIEMPRE:

  (1) FUENTE → DISCO: toda clase de contenido (ModItem / ModProjectile /
      ModNPC / ModDust / ModTile / ModWall / ModBuff) debe tener su PNG
      en su ruta de verdad — LA PROPIA (misma carpeta del .cs, el mismo
      nombre de la clase) o LA COMPARTIDA (el «override string Texture»
      de la casa: los FX toman prestada una textura de Effects/ u otra
      hermana — el guardián la sigue hasta su PNG).
  (2) DLL → .tmod: toda clase de contenido viva en la DLL compilada
      debe tener su rawimg DENTRO del .tmod publicado (la propia o la
      compartida — la que el override diga).
  (3) .tmod → DLL: (inversa) todo rawimg de contenido debe existir
      como clase o como textura prestada (las de Effects/ no cuentan:
      las pide el código a mano).
  (4) v6.116 — LAS CONVENCIONES tML (la lección v6.87 REGRESA al
      gate): todo ModTile con `TileID.Sets.HasOutlines[Type] = true`
      (y sin `override string HighlightTexture`) EXIGE su
      `{textura}_Highlight` EN DISCO y DENTRO DEL .tmod — el CLIENTE
      lo pide en ModTile.SetupContent() línea 145 y el headless NO lo
      caza (el servidor no carga texturas). La v6.115 murió en la
      máquina del usuario por exactamente esto: el check vivía solo
      en el viejo audit_assets.py que nadie corría desde v6.97.

USO:  python3 tools/audit_texturas_completas.py [.tmod]
      (sin argumento: usa el .tmod instalado del tML local)
Sale 0 si TODO vive; lista CADA ausencia si no. EL GATE DE PUBLICACIÓN:
ningún build se publica si este guardián no dice TODO VIVE.
"""
import os
import re
import sys
import zlib

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.join(AQUI, '..', 'AethonMod')
sys.path.insert(0, AQUI)
try:
    from parse_tmod import parse
except ImportError:
    parse = None

TMOD = sys.argv[1] if len(sys.argv) > 1 else \
    os.path.expanduser('~/.local/share/Terraria/tModLoader/Mods/AethonMod.tmod')

# === (1) FUENTE → DISCO ===
# LA CASA tiene clases intermedias (BolsaCategoria, ArmaTresCasas…) — la
# herencia se resuelve en TRANSITIVO: si la cadena de bases llega a un
# ModItem/ModProjectile/…, la clase ES contenido.
CLASES = re.compile(
    r'(?:public\s+)?(?:internal\s+)?(?:abstract\s+)?(?:sealed\s+)?(?:partial\s+)?class\s+(\w+)\s*:\s*([\w<>,\s.]+?)\s*(?:\{|where|//)')
MODS = {'ModItem', 'ModProjectile', 'ModNPC', 'ModDust', 'ModTile',
        'ModWall', 'ModBuff', 'ModPetal'}
PRESTADA = re.compile(r'override\s+string\s+Texture\s*=>\s*"([^"]+)"')
# v6.116 — LA CONVENCIÓN DEL RESALTADO (la lección v6.87): el tile que
# enciende HasOutlines EXIGE su _Highlight (salvo override propio).
HASOUTLINES = re.compile(r'HasOutlines\s*\[\s*Type\s*\]\s*=\s*true')
HL_PROPIA = re.compile(r'override\s+string\s+HighlightTexture')


def ruta_png(ruta_asset):
    """'AethonMod/Content/X/Y' → (la ruta del PNG en el árbol, la entrada del .tmod)"""
    if ruta_asset.startswith('AethonMod/'):
        ruta_asset = ruta_asset[len('AethonMod/'):]
    png = os.path.join(RAIZ, ruta_asset + '.png')
    return png, ruta_asset


# PASADA A: el mapa de herencia del árbol entero
herencia, tipo_directo, posiciones = {}, {}, {}
# v6.181 — LA LECCIÓN DEL SELLADO (la v6.180 no cargó en el cliente): el
# mapa de marcas debe cubrir TODAS las declaraciones de TODAS las clases
# de CADA archivo (los «hermanos» también cierran cuerpos). El fix partial
# v6.179 construyó las marcas solo con las declaraciones DE LA PROPIA clase:
# en un archivo multi-clase el cuerpo de la primera se tragaba a sus
# hermanas — con SUS overrides — y una clase SIN textura «pedía prestada»
# la de su hermana: OK falso, crash del cliente («Disabling Mod: AethonMod»).
decls_por_archivo = {}
for dirpath, _, archivos in os.walk(RAIZ):
    for a in archivos:
        if not a.endswith('.cs'):
            continue
        ruta = os.path.join(dirpath, a)
        texto = open(ruta, encoding='utf-8', errors='replace').read()
        for m in CLASES.finditer(texto):
            clase = m.group(1)
            bases = [b.strip().split('<')[0].split('.')[-1]
                     for b in m.group(2).split(',')]
            herencia[clase] = bases
            for b in bases:
                if b in MODS:
                    tipo_directo[clase] = b
            # v6.179 — LAS CLASES PARTIAL CUENTAN TODAS (la cura del falso
            # positivo: AtaqueJefeProjectile vive partida en DOS archivos
            # y el override Texture en solo UNO de ellos — si el walk caía
            # en el archivo sin override, el guardián lloraba PNG que SÍ
            # existía. Ahora cada declaración se guarda y la búsqueda del
            # override recorre TODOS los cuerpos de la clase).
            # v6.181 — la tupla ahora lleva la CABECERA de la declaración
            # (los modificadores de ESTA clase — el «abstract» se lee de
            # aquí, jamás de una ventana a ciegas que puede robar el de una
            # clase hermana y exentar a esta sin querer).
            posiciones.setdefault(clase, []).append((ruta, texto, m.start(), m.group(0)))
            decls_por_archivo.setdefault(ruta, []).append(m.start())

TIPOS = {}          # clase → el ModX de su cadena


def tipo_de(clase, visto=None):
    if clase in TIPOS:
        return TIPOS[clase]
    visto = visto or set()
    if clase in visto or clase not in herencia:
        return None
    visto.add(clase)
    for b in herencia[clase]:
        if b in MODS:
            TIPOS[clase] = b
            return b
        t = tipo_de(b, visto)
        if t:
            TIPOS[clase] = t
            return t
    return None


encontradas = {}      # clase → dict(tipo, cs, abstracta, png, entrada, modo)
# v6.179 — EL CUERPO COMPLETO DE LA CLASE: TODAS sus declaraciones (las
# `partial` del partido de los gigantes) — el override puede vivir en
# CUALQUIERA de sus archivos.
for clase, decls in posiciones.items():
    tipo = tipo_de(clase)
    if not tipo:
        continue
    rel = None
    abstracta = False
    hasoutlines = False
    hl_propia = False
    prestamo = None
    # v6.181 — LAS MARCAS GLOBALES DEL ARCHIVO: TODA declaración de clase
    # cierra el cuerpo de la anterior (la hermana también). El cuerpo JAMÁS
    # se traga a una clase que no es — la lección del SELLADO de la v6.180.
    for ruta, texto, ini, cabecera in decls:
        abstracta = abstracta or 'abstract ' in cabecera
        marcas = sorted(decls_por_archivo[ruta])
        i = marcas.index(ini)
        cuerpo = texto[ini:marcas[i + 1] if i + 1 < len(marcas) else len(texto)]
        if rel is None:
            rel = os.path.relpath(ruta, RAIZ)
        if not prestamo:
            prestamo = PRESTADA.search(cuerpo)
        hasoutlines = hasoutlines or bool(HASOUTLINES.search(cuerpo))
        hl_propia = hl_propia or bool(HL_PROPIA.search(cuerpo))
    if prestamo:
        png, entrada = ruta_png(prestamo.group(1))
        # v6.111 — LA EXENCIÓN VANILLA: una textura prestada de VANILLA
        # (Terraria/) VIVE EN EL JUEGO — no se exige en el disco del mod
        # ni dentro del .tmod (el guardián cazaba al DummyNegro con un
        # falso positivo desde la v6.105: el NPC_113 del muñeco de
        # pruebas jamás pudo estar en NINGÚN .tmod — es de Terraria).
        modo = 'vanilla' if prestamo.group(1).startswith('Terraria/') else 'prestada'
    else:
        # LA PROPIA: la convención de tML — la carpeta del .cs (la casa
        # mantiene namespace == carpeta) + el nombre de la clase
        carpeta = os.path.dirname(decls[0][0])[len(RAIZ.rstrip('/')) + 1:]
        png = os.path.join(RAIZ, carpeta, clase + '.png')
        entrada = carpeta + '/' + clase
        modo = 'propia'
    encontradas[clase] = {'tipo': tipo, 'cs': rel, 'abstracta': abstracta,
                          'png': png, 'entrada': entrada, 'modo': modo,
                          'hasoutlines': hasoutlines, 'hl_propia': hl_propia}

faltan_disco, total = [], 0
for clase, info in encontradas.items():
    if info['abstracta']:
        continue
    if info['modo'] == 'vanilla':
        continue          # la vanilla vive en el JUEGO (la exención)
    total += 1
    if not os.path.exists(info['png']):
        faltan_disco.append((info['tipo'], clase, info['modo'], info['cs'], info['png']))
print(f'(1) FUENTE → DISCO: {total} clases de contenido (herencia transitiva)')
if faltan_disco:
    for tipo, clase, modo, cs, png in faltan_disco:
        print(f'    ¡FALTA EL PNG ({modo})! {clase} ({tipo}) — {cs}')
        print(f'        esperado: {os.path.relpath(png, RAIZ)}')
else:
    print('    OK: toda clase tiene su PNG (la propia o la prestada del override)')

# ============================================================
#  v6.188 — LOS BYTES MÁGICOS (la letra: «al parecer apareció un error… al
#  final del nuevo log»): el usuario compiló desde ModSources y tML
#  DESACTIVÓ el mod en el empaquetado — «[FNA]: Image loading failed: unknown
#  image type»: un archivo de imagen sin cabecera reconocida (una copia
#  parcial de la carpeta, un archivo a cero bytes) tumba TODO el mod. El
#  guardián revisa ahora CADA archivo de imagen del árbol por sus bytes
#  mágicos (PNG · JPG · GIF · BMP) y por tamaño > 0 — la imagen muerta se
#  caza ANTES del build, no en la máquina del usuario.
# ============================================================
MAGICOS = (b'\x89PNG', b'\xff\xd8\xff', b'GIF8', b'BM')
imagenes_muertas = []
for raiz, _, archivos in os.walk(RAIZ):
    if os.sep + 'obj' in raiz + os.sep or os.sep + 'bin' in raiz + os.sep:
        continue
    for nombre in archivos:
        if not nombre.lower().endswith(('.png', '.jpg', '.jpeg', '.gif', '.bmp')):
            continue
        ruta = os.path.join(raiz, nombre)
        try:
            with open(ruta, 'rb') as fh: cab = fh.read(8)
        except OSError as e:
            imagenes_muertas.append((ruta, f'no se pudo leer: {e}')); continue
        if os.path.getsize(ruta) <= 0:
            imagenes_muertas.append((ruta, '0 bytes')); continue
        if not any(cab.startswith(m) for m in MAGICOS):
            imagenes_muertas.append((ruta, f'cabecera {cab[:4].hex()}'))
print(f'(5) v6.188 — LOS BYTES MÁGICOS: {len(imagenes_muertas)} imágenes muertas')
for ruta, porque in imagenes_muertas:
    print(f'    ¡IMAGEN MUERTA! {os.path.relpath(ruta, RAIZ)} — {porque}')

# === (2)+(3) DLL ↔ .tmod ===
if not parse or not os.path.exists(TMOD):
    print(f'(2) .tmod no disponible ({TMOD}) — la pasada del .tmod se salta')
    sys.exit(1 if (faltan_disco or imagenes_muertas) else 0)

d = open(TMOD, 'rb').read()
tmlver, nombre, ver, entradas, tend, fsize = parse(TMOD)
todos, off = {}, tend
for p, raw, comp in entradas:
    trozo = d[off:off + comp]
    todos[p] = trozo if comp == raw else zlib.decompress(trozo, -15)
    off += comp
print(f'(2) {nombre} v{ver}: {len(todos)} entradas, EOF {"OK" if off == fsize else "¡ROMPO!"}')

dentro = {p.rsplit('/', 1)[-1].rsplit('.', 1)[0]: p for p in todos if p.endswith('.rawimg')}
dll = todos.get('AethonMod.dll', b'')


def vive_en_dll(s):
    return s.encode() in dll or s.encode('utf-16-le') in dll


faltan_tmod = []
prestadas_usadas = set()
for clase, info in encontradas.items():
    if info['abstracta'] or not vive_en_dll(clase):
        continue          # la abstracta o la muerta no cuentan
    if info['modo'] == 'vanilla':
        continue          # la vanilla vive en el JUEGO (la exención)
    entrada = info['entrada']
    if not any(p == entrada + '.rawimg' for p in todos):
        faltan_tmod.append((info['tipo'], clase, info['modo'], entrada))
    else:
        prestadas_usadas.add(entrada)
print(f'(2) DLL → .tmod:')
if faltan_tmod:
    for tipo, clase, modo, entrada in faltan_tmod:
        print(f'    ¡FALTA DENTRO DEL .tmod ({modo})! {clase} ({tipo}) → {entrada}.rawimg')
else:
    print('    OK: toda clase viva en la DLL tiene su rawimg DENTRO (propio o prestado)')

# (3) la inversa: rawimgs de contenido SIN clase y SIN préstamo (los de
# Effects/ no cuentan — los pide el código a mano; y los *_Highlight son
# la CONVENCIÓN tML del HasOutlines — la lección de la v6.87)
sueltos = []
for p in todos:
    if not p.endswith('.rawimg') or '/Effects/' in p or '/Localization/' in p:
        continue
    if p.endswith('_Highlight.rawimg'):
        continue          # el compañero del resaltado (exigido por tML)
    if p.endswith('_Head.rawimg') or p.endswith('_Head_Boss.rawimg'):
        continue          # v6.152 — el retrato del [AutoloadHead] (convención tML)
    base = p.rsplit('/', 1)[-1].rsplit('.', 1)[0]
    ruta_asset = p[:-len('.rawimg')]
    if ruta_asset not in prestadas_usadas and not vive_en_dll(base):
        sueltos.append(p)
print(f'(3) .tmod → DLL (los sueltos):')
if sueltos:
    for p in sueltos:
        print(f'    rawimg sin clase: {p}')
else:
    print('    OK: ningún rawimg de contenido huérfano')

# === (4) v6.116 — LAS CONVENCIONES tML (el HasOutlines ⇒ _Highlight) ===
# LA LETRA: el usuario cargó la v6.115 y el mod SE DESACTIVÓ SOLO:
# «Asset could not be found: Content\Tiles\AltarPrismaTile_Highlight» —
# el prisma encendió HasOutlines (calco del altar) sin su máscara. El
# check existía desde la v6.87 (audit_assets.py) pero quedó HUÉRFANO
# cuando este guardián se volvió el gate: HOY VIVE AQUÍ, PARA SIEMPRE.
faltan_hl_disco, faltan_hl_tmod, tiles_hl = [], [], 0
for clase, info in encontradas.items():
    if (info['tipo'] != 'ModTile' or info['abstracta'] or info['hl_propia']
            or not info['hasoutlines']):
        continue
    if info['modo'] == 'vanilla':
        continue          # la textura prestada de vanilla vive en el juego
    tiles_hl += 1
    hl_png = info['png'][:-len('.png')] + '_Highlight.png'
    hl_entrada = info['entrada'] + '_Highlight'
    if not os.path.exists(hl_png):
        faltan_hl_disco.append((clase, hl_png))
    if parse and os.path.exists(TMOD) and not any(
            p == hl_entrada + '.rawimg' for p in todos):
        faltan_hl_tmod.append((clase, hl_entrada))
print(f'(4) CONVENCIONES (HasOutlines ⇒ _Highlight): {tiles_hl} tiles con outlines')
if faltan_hl_disco:
    for clase, hl in faltan_hl_disco:
        print(f'    ¡FALTA EL HIGHLIGHT EN DISCO! {clase} — {os.path.relpath(hl, RAIZ)}')
if faltan_hl_tmod:
    for clase, hl in faltan_hl_tmod:
        print(f'    ¡FALTA EL HIGHLIGHT EN EL .tmod! {clase} — {hl}.rawimg')
if not faltan_hl_disco and not faltan_hl_tmod:
    print('    OK: todo tile con HasOutlines trae su máscara (disco y .tmod)')

if faltan_disco or faltan_tmod or sueltos or faltan_hl_disco or faltan_hl_tmod or imagenes_muertas:
    print('\nGUARDIÁN DE TEXTURAS: ¡FALTA! — el build NO se publica hasta curar esto')
    sys.exit(1)
print('\nGUARDIÁN DE TEXTURAS: TODO VIVE ✔')
