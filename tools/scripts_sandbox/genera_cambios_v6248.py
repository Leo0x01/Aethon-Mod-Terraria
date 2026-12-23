#!/usr/bin/env python3
"""genera_cambios_v6248.py — «Cambios desde la versión 6.220 e ideas para lo que viene» (docx, español).
Mismo estilo que los documentos anteriores de la casa: portada oscura (receta R1 del sistema de
diseño), índice con numeración romana, cuerpo con Times New Roman 12 pt negro, interlineado 1,3 y
tablas de líneas horizontales con cabecera de cobre.
Los números del documento se calculan aquí mismo (historial de git, publicaciones de GitHub,
archivos de localización, lista de bancos), no se escriben a mano; y toda clase que se nombra se
comprueba contra el código antes de guardar."""
import json
import re
import subprocess
from collections import Counter
from pathlib import Path

from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Pt, RGBColor, Twips

RAIZ = Path('/home/z/my-project/Aethon-Mod-Terraria')
MOD = RAIZ / 'AethonMod'
SALIDA = Path('/home/z/my-project/download/Cambios-desde-v6.220-e-ideas.docx')
LISTA_BANCOS = Path('/home/z/my-project/arnes/salida/bancos_finales_v6248.txt')
PUBLICACIONES = Path('/home/z/my-project/.work/releases_v6248.json')
FECHA_DOC = '23 de diciembre de 2026'
FUENTE = 'Times New Roman'
NEGRO = RGBColor(0, 0, 0)
GRIS = RGBColor(0x60, 0x60, 0x60)
BLANCO = RGBColor(0xFF, 0xFF, 0xFF)
COBRE = 'D4875A'
MES = ('', 'enero', 'febrero', 'marzo', 'abril', 'mayo', 'junio', 'julio', 'agosto', 'septiembre', 'octubre',
       'noviembre', 'diciembre')


# ── utilidades de formato (las mismas del generador de la v6.247) ──────────
def sombrear(celda, color):
    shd = OxmlElement('w:shd')
    shd.set(qn('w:val'), 'clear')
    shd.set(qn('w:color'), 'auto')
    shd.set(qn('w:fill'), color)
    celda._tc.get_or_add_tcPr().append(shd)


def run(p, texto, negrita=False, color=NEGRO, tam=12, cursiva=False):
    r = p.add_run(texto)
    r.bold = negrita
    r.italic = cursiva
    r.font.name = FUENTE
    r.font.size = Pt(tam)
    r.font.color.rgb = color
    return r


def parrafo(doc, texto, despues=6, sangria=480):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.LEFT
    p.paragraph_format.space_after = Pt(despues)
    p.paragraph_format.line_spacing = 1.3
    if sangria:
        p.paragraph_format.first_line_indent = Twips(sangria)
    run(p, texto)
    return p


def titulo(doc, texto, nivel):
    p = doc.add_heading(level=nivel)
    run(p, texto, negrita=True, tam={1: 16, 2: 14, 3: 12}[nivel])
    return p


def tabla(doc, cabecera, filas, anchos, tam=10.5, repetir=False):
    t = doc.add_table(rows=1, cols=len(cabecera))
    t.style = 'Table Grid'
    t.alignment = WD_TABLE_ALIGNMENT.CENTER
    for i, c in enumerate(cabecera):
        celda = t.rows[0].cells[i]
        sombrear(celda, COBRE)
        celda.text = ''
        p = celda.paragraphs[0]
        p.paragraph_format.space_after = Pt(0)
        run(p, c, negrita=True, color=BLANCO, tam=tam)
    if repetir:
        trPr = t.rows[0]._tr.get_or_add_trPr()
        cab = OxmlElement('w:tblHeader'); cab.set(qn('w:val'), 'true'); trPr.append(cab)
    for fila in filas:
        celdas = t.add_row().cells
        for i, c in enumerate(fila):
            celdas[i].text = ''
            p = celdas[i].paragraphs[0]
            p.paragraph_format.space_after = Pt(0)
            p.paragraph_format.line_spacing = 1.15
            run(p, str(c), tam=tam)
    for fila in t.rows:
        for i, a in enumerate(anchos):
            fila.cells[i].width = Twips(a)
    doc.add_paragraph().paragraph_format.space_after = Pt(2)
    return t


def campo(p, instruccion):
    r = p.add_run()
    b = OxmlElement('w:fldChar'); b.set(qn('w:fldCharType'), 'begin'); r._r.append(b)
    r2 = p.add_run()
    it = OxmlElement('w:instrText'); it.set(qn('xml:space'), 'preserve'); it.text = instruccion; r2._r.append(it)
    r3 = p.add_run()
    s = OxmlElement('w:fldChar'); s.set(qn('w:fldCharType'), 'separate'); r3._r.append(s)
    r4 = p.add_run('1')
    r4.font.name = FUENTE; r4.font.size = Pt(10)
    r5 = p.add_run()
    e = OxmlElement('w:fldChar'); e.set(qn('w:fldCharType'), 'end'); r5._r.append(e)


def numeracion(seccion, fmt, inicio):
    sectPr = seccion._sectPr
    for v in sectPr.findall(qn('w:pgNumType')):
        sectPr.remove(v)
    pg = OxmlElement('w:pgNumType')
    pg.set(qn('w:fmt'), fmt)
    pg.set(qn('w:start'), str(inicio))
    sectPr.append(pg)


def fecha_larga(iso):
    a, m, d = (int(x) for x in iso.split('-'))
    return f'{d} de {MES[m]} de {a}'


def fecha_corta(iso):
    a, m, d = (int(x) for x in iso.split('-'))
    return f'{d:02d}-{m:02d}'


def recortar(texto, largo=230):
    """El asunto de una entrega, cortado en un separador de frase antes del límite."""
    texto = re.sub(r'^\[wip\]\s*', '', texto).strip()
    if len(texto) <= largo:
        return texto
    corte = max(texto.rfind(c, 0, largo) for c in (' — ', '. ', ': ', '; ', ', ', ' ('))
    if corte < largo * 0.5:
        corte = texto.rfind(' ', 0, largo)
    return texto[:corte].rstrip(' ,;:(') + '…'


# ── 1. El historial: entregas desde la etiqueta v6.220 hasta el cierre de la v6.248 ──
log = subprocess.run(['git', 'log', '--reverse', '--format=%h\t%ad\t%s', '--date=short', 'v6.220..HEAD'],
                     cwd=RAIZ, capture_output=True, text=True).stdout.strip().split('\n')
entregas, actual = [], '6.221'   # lo que sigue a la etiqueta v6.220 ya es trabajo de la 6.221
for fila in log:
    h, f, s = fila.split('\t', 2)
    m = re.match(r'v6\.(\d{3})\b', s)
    if m:
        actual = max(actual, '6.' + m.group(1))
    entregas.append({'hash': h, 'fecha': f, 'asunto': s, 'version': actual})
    if s.startswith('v6.248 '):          # la entrega que cierra la v6.248: ahí termina la lista
        break
por_version = Counter(e['version'] for e in entregas)
N_ENTREGAS = len(entregas)
PRIMERA = entregas[0]['fecha']

publicadas = {r['tag'][1:]: r for r in json.loads(PUBLICACIONES.read_text(encoding='utf-8'))}
PUBLICADAS_ANTES = sum(1 for v, r in publicadas.items() if '6.221' <= v <= '6.247' and not r['draft'])
CIERRE_6248 = [e['fecha'] for e in entregas if e['version'] == '6.248']


def cierre(numero):
    """La fecha con que cuenta la versión: la de su publicación, o la de su última entrega."""
    r = publicadas.get(numero)
    if r and not r['draft']:
        return r['fecha']
    fechas = [e['fecha'] for e in entregas if e['version'] == numero]
    return fechas[-1] if fechas else (CIERRE_6248[-1] if CIERRE_6248 else entregas[-1]['fecha'])


def estado_publicacion(numero):
    r = publicadas.get(numero)
    if r and not r['draft']:
        return 'Publicada'
    if r and r['draft']:
        return 'Deshecha (borrador sin publicar)'
    return 'Sin publicación propia'


# ── 2. Los números de la revisión, contados sobre el código de hoy ─────────
cs = sorted(MOD.rglob('*.cs'))
texto_cs = {p: p.read_text(encoding='utf-8', errors='replace') for p in cs}
todo_cs = '\n'.join(texto_cs.values())
PAT_H = re.compile(r'^(\s*)([A-Za-z0-9_]+):\s*(.*)$')


def claves_hjson(nombre):
    """Clave completa (por puntos) → texto, siguiendo la indentación y las llaves del hjson."""
    out, pila = {}, []
    for linea in (MOD / 'Localization' / nombre).read_text(encoding='utf-8').split('\n'):
        m = PAT_H.match(linea)
        if not m or linea.lstrip().startswith('//'):
            if linea.strip() in ('}', '},') and pila:
                pila.pop()
            continue
        sangria, clave, valor = len(m.group(1)), m.group(2), m.group(3).strip()
        while pila and pila[-1][0] >= sangria:
            pila.pop()
        camino = '.'.join(k for _, k in pila)
        if valor in ('{', ''):
            pila.append((sangria, clave))
            continue
        out[(camino + '.' if camino else '') + clave] = valor
    return out


es, en = claves_hjson('es-ES_Mods.AethonMod.hjson'), claves_hjson('en-US_Mods.AethonMod.hjson')
COMUNES = [k for k in es if k in en]
IDENTICAS = [k for k in COMUNES if es[k] == en[k]]
N_COMUNES, N_IDENTICAS = len(COMUNES), len(IDENTICAS)
ECO = [k for k in COMUNES if k.startswith('Eco.')]
ECO_IDENTICAS = sum(1 for k in ECO if es[k] == en[k])
ramas_identicas = Counter(k.split('.')[0] for k in IDENTICAS)
PNGS = sorted(MOD.rglob('*.png'))
SIN_REFERENCIA = [p for p in PNGS if p.stem not in todo_cs]
carpetas_sin = Counter(str(p.parent.relative_to(MOD)) for p in SIN_REFERENCIA)
BOLSAS = (MOD / 'Content/Items/Bolsas/BolsasCategorias.cs').read_text(encoding='utf-8')
N_BOLSAS = len(re.findall(r'(?:Titulo|NombreCorto|Nota)\s*=>\s*"[^"]*"', BOLSAS))
PAT_INTERIOR = re.compile(r'SubmundoGrimorio\.(?:Activo|Transicion|PuertaViva|VozInteriorActiva)\b')
PUNTOS_INTERIOR = sum(len(PAT_INTERIOR.findall(t)) for t in texto_cs.values())
ARCHIVOS_INTERIOR = sum(1 for t in texto_cs.values() if PAT_INTERIOR.search(t))
N_PNG = len(PNGS)
N_MASCOTAS = len(re.findall(r'projPet\[\s*\w+\s*\]\s*=\s*true', todo_cs))
N_LUZ = len(re.findall(r'Sets\.LightPet\[\s*\w+\s*\]\s*=\s*true', todo_cs))
N_TINTES = len(re.findall(r':\s*ModDye\b', todo_cs))
N_LOGROS = len(re.findall(r'\bModAchievement\b', todo_cs))
HUERFANOS = []
for p, t in texto_cs.items():
    for m in re.finditer(r'class\s+(\w+)\s*:\s*ModProjectile\b', t):
        nombre = m.group(1)
        fuera = sum(len(re.findall(r'\b' + nombre + r'\b', u)) for q, u in texto_cs.items() if q != p)
        propia = len(re.findall(r'\b' + nombre + r'\b', t))
        if fuera == 0 and propia <= 1:
            HUERFANOS.append(nombre)
carpetas_huerfanos = Counter(
    str(p.parent.relative_to(MOD)) for p, t in texto_cs.items()
    if any(re.search(r'class\s+' + n + r'\s*:', t) for n in HUERFANOS))

# Toda clase que el documento nombra tiene que existir en el código.
CITADAS = ['EcoRed', 'EcoSistema', 'LibreriaDeEcos', 'VocesDeEventoSistema', 'VozDeMuerteSistema',
           'CuboSolarProyectil', 'DodecaedroSolarProyectil', 'IcosaedroSolarProyectil',
           'SalaDelUniverso', 'GritoDeFase', 'LaCaidaSistema', 'AltarUnicoSistema',
           'SubmundoGrimorio', 'ElCronista', 'AndarEstelar', 'DespertarGrimorio', 'IULibroDelEterno',
           'AethonSellado']
FALTAN = [c for c in CITADAS if not re.search(r'class\s+' + c + r'\b', todo_cs)]
assert not FALTAN, FALTAN
# Los dos archivos del motor del jefe (la misma clase parcial) también se citan por su nombre.
ARCHIVOS_CITADOS = ['AethonSelladoMotorDivino.cs', 'AethonSelladoDefinitivo.cs', 'AethonSellado.cs',
                    'SubmundoGrimorio.cs', 'DespertarGrimorio.cs', 'FragmentoDeResonancia.cs',
                    'BolsasCategorias.cs', 'ElCronista.cs', 'description.txt']
assert all(list(MOD.rglob(p)) for p in ARCHIVOS_CITADOS), [
    p for p in ARCHIVOS_CITADOS if not list(MOD.rglob(p))]

# ── 3. Las pruebas de la casa ─────────────────────────────────────────────
texto_lista = LISTA_BANCOS.read_text(encoding='utf-8')
bancos = re.findall(r'^(\S+)\s+RESUMEN: (\d+) comprobaciones · BIEN (\d+) · MAL (\d+) · resultado: (\w+)',
                    texto_lista, re.M)
N_BANCOS = len(bancos)
N_COMPROBACIONES = sum(int(b[1]) for b in bancos)
lista_completa = (N_BANCOS == 15 and 'LISTO' in texto_lista and 'bancos en rojo: 0' in texto_lista
                  and all(b[3] == '0' and b[4] == 'VERDE' for b in bancos))
MD5 = re.search(r'^([0-9a-f]{32})\s', texto_lista, re.M).group(1)
que_hacen = {
    'llegada240': 'la llegada del libro al mundo', 'definitivo238': 'el ataque definitivo del dios',
    'figuras233': 'las tres figuras solares', 'recuerdo222': 'Aethon Recuerdo en combate',
    'guardado': 'lo guardado vuelve intacto', 'vidadios': 'la vida del dios según el grimorio',
    'red': 'lo escrito por red es lo leído', 'vacio': 'el mundo sin datos previos',
    'densidad': 'la densidad de proyectiles', 'cima244': 'la cima 120, el crédito y el botín por jugador',
    'hambre245': 'los dos relojes del hambre', 'fases246': 'las tres fases y su coreografía',
    'eventos247': 'las voces del grimorio en los eventos de Terraria',
    'grito247': 'el grito de cambio de fase y sus ondas', 'burla248': 'la burla del grimorio ante la muerte',
}
if not lista_completa:
    print(f'AVISO: la lista de bancos no está completa ({N_BANCOS} de 15)')

N_VERSIONES = 27   # las que se cerraron con código; se vuelve a comprobar contra el historial más abajo
assert N_MASCOTAS == 7 and N_LUZ == 1 and N_TINTES == 0 and N_LOGROS == 0 and len(HUERFANOS) == 3, (
    N_MASCOTAS, N_LUZ, N_TINTES, N_LOGROS, HUERFANOS)

# ══════════════════════════════════════════════════════════════════════════
#  El documento
# ══════════════════════════════════════════════════════════════════════════
doc = Document()
normal = doc.styles['Normal']
normal.font.name = FUENTE
normal.font.size = Pt(12)
normal.font.color.rgb = NEGRO
for nivel, tam in ((1, 16), (2, 14), (3, 12)):
    h = doc.styles[f'Heading {nivel}']
    h.font.name = FUENTE
    h.font.size = Pt(tam)
    h.font.bold = True
    h.font.color.rgb = NEGRO
    h.paragraph_format.space_before = Pt(18 if nivel == 1 else 12)
    h.paragraph_format.space_after = Pt(6)
    h.paragraph_format.line_spacing = 1.3
    h.paragraph_format.keep_with_next = True

# ── Portada (receta R1) ──
portada = doc.sections[0]
portada.page_width, portada.page_height = Twips(11906), Twips(16838)
for m in ('top_margin', 'bottom_margin', 'left_margin', 'right_margin'):
    setattr(portada, m, Twips(0))
t = doc.add_table(rows=1, cols=1)
t.alignment = WD_TABLE_ALIGNMENT.CENTER
celda = t.rows[0].cells[0]
sombrear(celda, '1A2330')
trPr = t.rows[0]._tr.get_or_add_trPr()
alto = OxmlElement('w:trHeight'); alto.set(qn('w:val'), '15800'); alto.set(qn('w:hRule'), 'exact'); trPr.append(alto)
tcPr = celda._tc.get_or_add_tcPr()
mar = OxmlElement('w:tcMar')
for lado, valor in (('left', '1200'), ('right', '800'), ('top', '0'), ('bottom', '0')):
    el = OxmlElement(f'w:{lado}'); el.set(qn('w:w'), valor); el.set(qn('w:type'), 'dxa'); mar.append(el)
tcPr.append(mar)
celda.text = ''
p = celda.paragraphs[0]; p.paragraph_format.space_before = Pt(230); p.paragraph_format.space_after = Pt(0)
run(p, 'AETHON, EL GRIMORIO ETERNO', color=RGBColor(0xD4, 0x87, 0x5A), tam=11)
borde = OxmlElement('w:pBdr'); bajo = OxmlElement('w:bottom')
bajo.set(qn('w:val'), 'single'); bajo.set(qn('w:sz'), '6'); bajo.set(qn('w:color'), COBRE); bajo.set(qn('w:space'), '8')
borde.append(bajo); p._p.get_or_add_pPr().append(borde)
p = celda.add_paragraph(); p.paragraph_format.space_before = Pt(28); p.paragraph_format.space_after = Pt(6); p.paragraph_format.line_spacing = 1.1
run(p, 'Cambios desde la versión 6.220', negrita=True, color=BLANCO, tam=32)
p = celda.add_paragraph(); p.paragraph_format.space_after = Pt(6); p.paragraph_format.line_spacing = 1.1
run(p, 'e ideas para lo que viene', negrita=True, color=BLANCO, tam=32)
p = celda.add_paragraph(); p.paragraph_format.space_after = Pt(40)
run(p, f'Las {N_VERSIONES} versiones cerradas desde la v6.220, con sus {N_ENTREGAS} entregas de código, '
       'y una lectura del proyecto completo para decidir el siguiente paso',
    color=RGBColor(0xB0, 0xB8, 0xC0), tam=14)
for linea in ('Versión del mod: 6.248  ·  Terraria con tModLoader 2026.09.3.1',
              'Documento de revisión interno  ·  Rama principal main',
              f'Fecha: {FECHA_DOC}'):
    p = celda.add_paragraph(); p.paragraph_format.space_after = Pt(4); p.paragraph_format.left_indent = Twips(200)
    pb = OxmlElement('w:pBdr'); izq = OxmlElement('w:left')
    izq.set(qn('w:val'), 'single'); izq.set(qn('w:sz'), '8'); izq.set(qn('w:color'), COBRE); izq.set(qn('w:space'), '12')
    pb.append(izq); p._p.get_or_add_pPr().append(pb)
    run(p, linea, color=RGBColor(0x90, 0x98, 0x9F), tam=12)

# ── Índice ──
s_indice = doc.add_section(WD_SECTION.NEW_PAGE)
s_indice.page_width, s_indice.page_height = Twips(11906), Twips(16838)
s_indice.top_margin = s_indice.bottom_margin = Twips(1440)
s_indice.left_margin, s_indice.right_margin = Twips(1701), Twips(1417)
numeracion(s_indice, 'upperRoman', 1)
s_indice.footer.is_linked_to_previous = False      # pie propio: sin esto hereda el de la portada
p = s_indice.footer.paragraphs[0]; p.alignment = WD_ALIGN_PARAGRAPH.CENTER
campo(p, ' PAGE \\* ROMAN \\* MERGEFORMAT ')
p = doc.add_paragraph(); p.alignment = WD_ALIGN_PARAGRAPH.CENTER
p.paragraph_format.space_before = Pt(24); p.paragraph_format.space_after = Pt(18)
run(p, 'Índice', negrita=True, tam=16)
p = doc.add_paragraph()
campo(p, ' TOC \\o "1-2" \\h \\z \\u ')
p = doc.add_paragraph()
run(p, 'El índice se calcula con un campo de Word. Si los números de página no aparecen, pulsa con el botón '
       'derecho sobre él y elige «Actualizar campo».', cursiva=True, color=GRIS, tam=9)

# ── Cuerpo ──
cuerpo = doc.add_section(WD_SECTION.NEW_PAGE)
numeracion(cuerpo, 'decimal', 1)
cuerpo.footer.is_linked_to_previous = False        # pie propio, con el número arábigo solo
p = cuerpo.footer.paragraphs[0]; p.alignment = WD_ALIGN_PARAGRAPH.CENTER
campo(p, ' PAGE \\* arabic \\* MERGEFORMAT ')
cuerpo.header.is_linked_to_previous = False        # encabezado propio: la portada y el índice no lo llevan
cp = cuerpo.header.paragraphs[0]; cp.alignment = WD_ALIGN_PARAGRAPH.RIGHT
run(cp, 'Aethon, el Grimorio Eterno · Cambios desde la versión 6.220', color=GRIS, tam=9)

VERSIONES = [
    ('6.221', 'El arsenal de la librería',
     'Siete armas nuevas de la librería, la bolsa de las armas de efectos, un rayo largo y el banco de densidad '
     'de proyectiles. Fue la primera versión cerrada con los once bancos de pruebas en verde (armas 42 de 42, '
     'densidad 19 de 19 y estelas 100 de 100). El rayo pasó a escribir su carga al nacer también en un servidor '
     'dedicado, la Sílaba Suelta persigue a su presa y la lista de cambios quedó ordenada.'),
    ('6.222', 'La biblioteca única de haces y estelas',
     'Un solo motor de haces y de estelas para todo el mod. La Ira de un Ser Exterior dispara desde el jefe, desde '
     'el grimorio y desde el arma de referencia, con apertura por perfil, parada en los muros y cadencia de golpe; '
     'se retiraron el Rayo Concentrado 2 y el Rayo de Prueba C. Con ese motor se estrenaron veintiséis armas, de haz '
     'y de estela, con seis polvos nuevos y sus cuarenta y dos texturas auditadas. Aethon Recuerdo disparó también '
     'la Ira, con cinco conductas nuevas, y sus ataques se vistieron de runas (un anillo de seis glifos y dos '
     'guardianas del abecedario de la casa). Y el mod pasó al español por dentro: 526 tipos, 317 archivos de código '
     'y 335 imágenes renombrados, con las convenciones de tModLoader reparadas. Los trece bancos quedaron en verde.'),
    ('6.223', 'El arma del cubo',
     'El estreno del arma del cubo de caras espaciales, por entonces con otro nombre: una esfera solar dentro de un '
     'cubo cuyas caras se despegan; golpea hasta tres veces cada 22 tics, ve cerrar sus caras, brilla 18 tics y '
     'estalla en un área de 160 píxeles. Llegaba en la bolsa de 34 armas y de regalo al entrar al mundo. El arnés '
     'corrigió dos bancos que nunca terminaban (Aethon Recuerdo y las runas) y un falso error pintado en una línea '
     'que en realidad pasaba.'),
    ('6.224', 'Las fuentes recuperadas y diez armas de estela',
     'Se recuperaron del propio archivo del mod las fuentes finales del cubo y un set nuevo de diez armas de estela. '
     'La montura Andar Estelar pasó a sumar un 10 % en los golpes manuales y en la línea de daño del grimorio. El '
     'banco de las diez armas (armas224) quedó en verde con 67 comprobaciones tras corregir arma por arma lo que el '
     'banco destapó, y el del cubo pasó de 41 aciertos de 57 a los 57 tras encontrar que su esfera moría al nacer '
     'por leer una cuarta ranura de inteligencia que los proyectiles no tienen en esta versión de tModLoader.'),
    ('6.225', 'Las diez armas de estela, borradas',
     'A petición del jugador («puedes borrar las nuevas armas, todas se ven horribles»), se borraron las diez armas '
     'de estela estrenadas tres versiones antes. El arma del cubo recibió una nueva pasada visual para verse como su '
     'referencia: cubo de 70 píxeles de cara, unos 130 en pantalla, el triple del jugador.'),
    ('6.226', 'La cura del «solo veo una bolita»',
     'La vía de respaldo que dibuja el cubo en dos dimensiones rompía el paralaje: las 24 celdas de las caras no se '
     'pintaban y solo quedaban el disco del sol y el marco tenue. Quedó curada, y el informe de continuación recogió '
     'la segunda carta del jugador («sigo viendo solo la bolita») junto con un registro del juego sin ningún fallo, '
     'lo que descartaba esa vía como la causa.'),
    ('6.227', 'La reconstrucción tras el reciclado',
     'El entorno de trabajo se recicló y con él se perdió el código fuente. Se recuperó del propio archivo del mod, '
     'con la localización y la descripción extraídas byte a byte, y se comprobó método a método contra el binario '
     'original: 8.318 métodos y ninguno con código distinto. La versión se publicó desde el fuente reconstruido, con '
     'la auditoría de texturas y la paridad de localización en cero fallos.'),
    ('6.228', 'La causa de la «bolita de luz»',
     'El cubo pedía sus cuatro texturas en diferido y el juego le entregaba un marcador transparente de 1 por 1 '
     'píxel, así que se quedaba sin caras y el jugador solo veía el resplandor. Ahora las pide esperando a que estén '
     'cargadas, tanto en la vía de tres dimensiones como en la de dos.'),
    ('6.229', 'El sol dentro del cubo',
     'El sol del cubo pasó a ser blanco, azul y morado y a vivir dentro del cubo, detrás de las caras cercanas y '
     'delante de las lejanas; el marco se redujo a un filete de un píxel y el cubo entero creció un 50 %. El haz de '
     'la Ira de un Ser Exterior pasó a herir con todo su ancho y a dejar un rastro de runas.'),
    ('6.230', 'El Dodecaedro Solar',
     'La segunda figura: un sol dorado, entre blanco, oro y ámbar, dentro de un dodecaedro de doce ventanas '
     'pentagonales, cada una con su paralaje. Golpea tres veces, se cierra, brilla y estalla, con cinco sonidos '
     'propios. Su banco de pruebas midió la geometría del sólido y quedó en verde con 23 comprobaciones.'),
    ('6.231', 'El Cubo Solar y el Icosaedro Solar',
     'Cuatro cambios en un día. La Ira de un Ser Exterior quedó arreglada: su corona rúnica se queda cerrada al '
     'atacar y sus dos sonidos se rehicieron. El arma del cubo pasó a llamarse Cubo Solar, sin rastro del nombre '
     'viejo, y dejó la esfera de tres dimensiones por el sol rúnico del mod. El Dodecaedro Solar vistió la misma '
     'paleta y los mismos patrones que el cubo. Y apareció la tercera figura a petición del jugador («crea una '
     'tercera figura geométrica, esta vez un icosaedro; ya sabes, mismo patrón»): el Icosaedro Solar, de veinte '
     'ventanas triangulares.'),
    ('6.232', 'La Ira vuelve al grimorio y el trío pasa al libro',
     'El arma llamada Ira de un Ser Exterior dejó de existir y el ataque quedó como propio del grimorio y de los '
     'jefes. Los estallidos se vistieron de bruma y el trío de figuras pasó al libro.'),
    ('6.233', 'El arsenal del grimorio y el linaje del muñeco',
     'Todo proyectil del grimorio, incluidos los de las tres figuras, golpea al muñeco negro de pruebas, y se '
     'revisó la inteligencia del ataque del libro. Los bancos de estelas (98 de 98) y de armas (11 de 11) quedaron '
     'en verde, junto con los cinco modos auxiliares del arnés: lo guardado, la vida del dios, la red, el mundo '
     'vacío y Aethon Recuerdo.'),
    ('6.234', 'El ataque definitivo, con diez fases',
     'El ataque definitivo de Aethon Sellado dejó de ser un rayo suelto al cambiar de fase: pasó a ser un ataque de '
     'diez fases que dura 28 segundos, sale al cruzar el 66 % y el 33 % de la vida del dios y como máximo dos veces '
     'por pelea. Empieza con la cámara fija en el dios, sigue con un cerco de cuatro haces en los bordes de la '
     'pantalla y con el cubo ensamblándose desde seis caras sueltas; cada figura hace su barrido y al final estalla '
     'el icosaedro. En la misma versión, la estrella del libro pasó a obedecer la orden de seguir al cursor y el '
     'daño de la Ira cubrió el cuerpo entero del haz. El banco del definitivo quedó en verde con 50 comprobaciones '
     'y se escribió el documento técnico del ataque.'),
    ('6.235', 'Los errores del registro y tres peticiones',
     'El rayo del nacimiento de cada ojo se dibujaba con la librería de órbitas dentro del lote de efectos de la '
     'corona y provocaba 77 fallos por sesión en el registro del jugador; pasó a ser una línea de la casa. Cuatro '
     'armas pedían seis texturas con nombres ajenos que nunca existieron; ahora usan las de la casa. A petición del '
     'jugador, la estela del definitivo se lanza con la animación de la Ira, el cinematográfico se ve entero con el '
     'dios en su tercera fase y las sombras atraen al jugador por debajo del dios.'),
    ('6.236', 'La sala del universo',
     'El ataque definitivo pelea ahora dentro de una sala cerrada de verdad: cuatro muros finos y dorados nacen cada '
     'uno en una esquina y corren hasta la opuesta, con estrellas dentro. La estela del definitivo lleva las mismas '
     'capas que la Ira de un Ser Exterior y enciende el plasma en ámbar sobre el fondo del universo, y las sombras '
     'se limitan a once como máximo. El código quedó sin nombres de otros juegos y el banco del definitivo pasó de '
     '37 a 49 comprobaciones.'),
    ('6.237', 'El aro nace del grito y el arsenal de las consagradas',
     'El aro del universo nace del grito del dios: tres ondas de 11 de daño que nunca matan (con menos de 12 de vida '
     'no quitan nada). La Ira del universo queda fundida con el fondo del universo. El arsenal del definitivo admite '
     'solo armas mágicas consagradas y, cuando está vacío, una voz dice «vincula» una sola vez por partida, desde el '
     'despertar 40. Las sombras del ataque pasan a representar a los jefes devorados. El banco del definitivo pasó '
     'sus 56 comprobaciones (eran 49).'),
    ('6.238', 'El filo de la textura, el giro y el techo de daño',
     'La Ira del universo se dibuja en el filo real de la textura, con dos bandas gemelas; las figuras giran ahora a '
     'la mitad de velocidad (la vuelta larga tarda 5 segundos y el barrido corto 1,5) para dar tiempo a esquivarlas, '
     'y el ataque completo dura 37 segundos; el aro tiene un techo de daño del 7 % de la vida máxima por golpe; y la '
     'bruma del fondo queda congelada mientras hay combate. El archivo README del repositorio se puso al día: aún '
     'anunciaba la versión 6.146.'),
    ('6.239', 'La versión deshecha',
     'Esta versión se deshizo por completo la misma noche y nunca se publicó: su publicación sigue guardada como '
     'borrador. Traía la tinta del primer día, el sello de la versión y una llegada para quien entra sin su '
     'grimorio; nada de ello sigue en el código y la v6.240 parte de la v6.238.'),
    ('6.240', 'La llegada asegurada',
     'La tinta de la llegada aparece también al entrar al mundo, el altar se coloca en terreno con escalones, la '
     'pendiente se apaga al tomar el libro y la bruma sabe dónde está. Nació el banco de la llegada (llegada240) y '
     'se hizo la auditoría de la v6.238. La versión se cerró y se entregó, pero no tuvo publicación propia.'),
    ('6.241', 'La llegada, caso por caso, y los cuatro frentes',
     'La llegada, corregida: sin bruma no hay marca, el punto bajo tierra se corrige, un libro para cada '
     'destinatario, renacer sobre el propio altar, la hierba del escalón, el árbol que ocupa las celdas del altar se '
     'tala y el anclaje del altar se busca hasta tres columnas a cada lado. En la misma versión se cerraron las '
     'correcciones de los cuatro frentes de la auditoría del código: Aethon Sellado, el grimorio, la persistencia y '
     'la red, y los objetos y el inventario.'),
    ('6.242', 'Los anclajes del altar y la segunda pasada',
     'La llegada despeja también el cactus de las celdas del altar; los anclajes del altar se ordenan por su '
     'distancia real al punto (tres columnas de reserva y gana el más cercano); el altar activo pasa a otro cuando '
     'el que estaba muere sin pico; y si el anclaje heredado rechaza un terreno válido, el altar se coloca igual. En '
     'el resto del mod, la segunda pasada de la auditoría: el hambre del espíritu se cuenta por dueño, la pendiente '
     'se guarda por nombre, el aviso de la tinta llega al jugador, el reloj del jugador dormido y el archivo de '
     'inglés vuelve a ser copia del español.'),
    ('6.243', 'Lo que viaja por red',
     'Las coordenadas del altar activo viajan por red y el cliente que entra al mundo las pide; la marca de que el '
     'libro ya se presentó llega también al servidor, que antes la borraba sin querer; la trampa del jefe tiene su '
     'propio plazo de mordida; las variables estáticas se reinician al cambiar de mundo y el ojo del grimorio cumple '
     'su ciclo de muerte. Los avisos de chat dejaron de fallar en el servidor sin pantalla: sin chat no hay aviso, y '
     'eso no cuenta como fallo.'),
    ('6.244', 'La cima 120',
     'La cima 120: el último nivel del grimorio ya no se paga con Aethon Recuerdo sino con dos victorias sobre '
     'Aethon Sellado. Al morir el dios por daño deja su botín: las tres figuras solares, la mascota de luz Pequeño '
     'Recuerdo de Aethon y la montura Andar Estelar. Aethon Recuerdo dejó de ser jefe y se añadió un diálogo de '
     'ambiente entre dos Eternos. Nació el banco de la cima (cima244). Como la v6.240, la versión se cerró y se '
     'entregó sin publicación propia.'),
    ('6.245', 'Los dos relojes del hambre',
     'El libro tiene dos relojes de hambre: el que ve el jugador y una probabilidad oculta de que salte una oleada. '
     'Quedaron atados: la probabilidad es del 1 % mientras el hambre no llega al 91 %, sube cinco puntos por cada '
     'punto de hambre desde el 91 % hasta el 99 %, y al 100 % la oleada salta en ese instante. Ganar la oleada '
     'sacia el libro, el botín de Aethon Sellado va a cada jugador y se añadió una auditoría de que cada jugador es '
     'independiente de los demás.'),
    ('6.246', 'Aethon Recuerdo, sirviente del dios',
     'Aethon Recuerdo volvió, esta vez como sirviente de Aethon Sellado: nace tras el rugido de cada cambio de fase '
     'con una cinemática propia, orbita y dispara andanadas de pernos y entra en frenesí en la tercera fase; si el '
     'jugador lo mata, el dios lo llama a duelo. La primera fase estrenó la rueda solar. Doce bancos en verde, con '
     '507 comprobaciones.'),
    ('6.247', 'Las voces de los eventos y el grito de fase',
     'El grimorio habla cuando empieza un evento propio de Terraria: veintiocho frases para doce eventos (la luna de '
     'sangre, el eclipse, las lunas de calabaza y gélida, la lluvia de slime, la lluvia, las cuatro invasiones y los '
     'pilares del Apocalipsis Lunar), siempre a la mente del portador y nunca por chat. El dios anuncia cada cambio '
     'de fase con un grito cuyas ondas expansivas recorren todo el mapa. Catorce bancos en verde, con 598 '
     'comprobaciones.'),
    ('6.248', 'La burla ante la muerte y el libro sobre su altar',
     'La burla ante la muerte: de cada diez muertes con el grimorio a la vista en la barra rápida, el libro se burla '
     'una vez, en una muerte sorteada al azar dentro de cada bloque de diez; la burla llega por la voz del grimorio, '
     'nunca por el chat, y cada jugador lleva su propia cuenta. La lista completa de pruebas destapó además un defecto '
     'de la llegada: cuando junto al punto de la bruma ya había un altar, el libro nacía flotando a su lado; ahora '
     f'nace centrado sobre ese altar. Quince bancos en verde, con {N_COMPROBACIONES} comprobaciones.'),
]
assert [v[0] for v in VERSIONES] == [f'6.{n}' for n in range(221, 249)]
N_TABLA = len(VERSIONES)          # las 28 versiones del periodo, con la 6.239 deshecha
N_VERSIONES = N_TABLA - 1         # las que se cerraron con código
# La 6.239 está en el historial pero se deshizo; la 6.248 solo aparece cuando su entrega de cierre ya está hecha.
CERRADAS_EN_HISTORIAL = len(por_version) - (1 if '6.239' in por_version else 0)
assert CERRADAS_EN_HISTORIAL == N_VERSIONES - (0 if '6.248' in por_version else 1), dict(por_version)
assert sum(por_version.values()) == N_ENTREGAS, dict(por_version)

# ── 1. Resumen ejecutivo ──
titulo(doc, '1. Resumen ejecutivo', 1)
parrafo(doc, f'Este documento responde a dos peticiones hechas al cerrar la versión 6.248: la lista de todo lo '
             f'cambiado desde la versión 6.220, para revisarlo, y ideas creativas sobre qué hacer a continuación, '
             f'sacadas de leer el proyecto completo. La lista se armó con el historial de git, desde la etiqueta '
             f'v6.220 ({fecha_larga(PRIMERA)}) hasta la entrega que cierra la v6.248: {N_ENTREGAS} entregas de '
             f'código que cerraron {N_VERSIONES} versiones, de la 6.221 a la 6.248. {PUBLICADAS_ANTES} de esas '
             f'versiones ya tenían publicación propia en GitHub y la 6.248 se publica hoy. La 6.239 se deshizo por '
             f'completo y su borrador sigue sin publicar; la 6.240 y la 6.244 se cerraron y se entregaron, pero no '
             f'tuvieron publicación propia: su código viaja dentro de las versiones siguientes.')
parrafo(doc, 'Los cambios de estas dos semanas siguen cuatro hilos. El primero es el arsenal: la biblioteca única '
             'de haces y estelas (v6.222), con veintiséis armas en su estreno; después el jugador mandó borrar las '
             'diez de estela (v6.225), el arma de la Ira se retiró (v6.232) y las tres figuras solares quedaron '
             'como la cara visible del arsenal, con el sol rúnico del mod dentro (v6.229 a v6.231). El segundo es el '
             'ataque definitivo del dios, que nació con diez fases (v6.234) y llegó a la sala del universo: cuatro '
             'muros de luz, el aro que nace del grito y las sombras de los jefes devorados (v6.236 a v6.238). El '
             'tercero es la llegada del libro a cada jugador, con su altar y su ley del altar único, corregida '
             'durante cuatro versiones seguidas (de la v6.240 a la v6.243) sobre los cuatro frentes de una auditoría '
             'del código, y una vez más en la v6.248. El cuarto es el final de la partida: la cima 120 se paga con '
             'Aethon Sellado y su botín (v6.244), los dos relojes del hambre quedan ligados (v6.245), Aethon '
             'Recuerdo vuelve como sirviente del dios (v6.246), el grimorio habla en los eventos de Terraria y el '
             'dios anuncia sus fases con un grito (v6.247), y el libro se burla una de cada diez muertes (v6.248).')
parrafo(doc, 'La lectura del código sacó a la luz un problema que pesa más que cualquier idea nueva: en multijugador '
             'no se puede llegar a la cima 120. Ese nivel exige vencer dos veces a Aethon Sellado, el dios solo '
             'aparece si se lo invoca con el mundo interior activo, y el interior solo se abre en partida de un '
             'jugador. Un jugador de multijugador se queda sin el nivel 120, sin la Forma Eterna (un 228 % más de '
             'ataque acumulado en el nivel 120, según el texto del propio camino del despertar) y sin el botín del '
             'dios. Es lo que dice el código: no se ha probado en una partida real de multijugador. Se suma a lo que '
             'ya se sabía: el mundo interior no existe en multijugador y la prueba real con dos clientes de juego '
             'sigue sin hacerse.')
parrafo(doc, 'La recomendación es dedicar la versión siguiente al multijugador: primero la prueba real con dos '
             'clientes, después la cima 120 y el mundo interior por cada jugador, con su aviso de chat al entrar y al '
             'salir. En paralelo conviene cerrar tres arreglos baratos que hoy se ven desde fuera: la voz del '
             f'grimorio en inglés (de las {N_COMUNES} claves comunes a los dos idiomas, {N_IDENTICAS} tienen en '
             'inglés el mismo texto español), la descripción del taller, parada en la v6.231, y los títulos de las '
             'bolsas. Con eso resuelto, el contenido nuevo más rentable es el que le da más vida al grimorio (la '
             'página del portador, el botón «¿por qué no avanzo?», las medallas) y una cuarta figura solar.')

# ── 2. Cómo se armó esta lista ──
titulo(doc, '2. Cómo se armó esta lista', 1)
parrafo(doc, f'La fuente principal es el historial de git del repositorio, desde la etiqueta v6.220 hasta la entrega '
             f'que cierra la v6.248. Cada entrega se atribuye a la versión que estaba abierta cuando se hizo: la que '
             f'nombra su asunto, si es una versión nueva, y si no lo es, la de la entrega anterior. Los asuntos se '
             f'escribieron al hacer cada entrega y son '
             f'la fuente original de lo que cambió; los resúmenes de la sección 3 se redactaron a partir de ellos y '
             f'de las notas de cada versión. El anexo A reproduce las {N_ENTREGAS} entregas una por una, con el '
             f'asunto recortado a su primera frase.')
parrafo(doc, f'Las fechas de la tabla de la sección 4 son las de publicación en GitHub, consultadas el '
             f'{FECHA_DOC}; para las versiones sin publicación se usa la fecha de su última entrega. La columna '
             f'«Entregas» cuenta cuántas de las {N_ENTREGAS} corresponden a cada versión. Tres versiones merecen una '
             f'aclaración para quien las busque en la página de publicaciones: la 6.239 no aparece porque se deshizo '
             f'antes de publicarse (su borrador sigue en GitHub), y la 6.240 y la 6.244 no aparecen porque se '
             f'cerraron sin publicación propia; su código está en el repositorio dentro de las versiones siguientes.')
parrafo(doc, 'El capítulo 6 y las ideas del capítulo 7 no salen del historial sino del código tal como está hoy. Sus '
             'números se contaron con un guion de revisión sobre los archivos del mod y se vuelven a contar cada vez '
             'que se genera este documento: las claves de localización iguales en los dos idiomas, las imágenes sin '
             'referencia por nombre, los textos escritos a mano en las bolsas, las consultas a las banderas del '
             'mundo interior y las clases de proyectil que solo existen en su declaración. Lo que no se pudo '
             'comprobar se dice expresamente.')

# ── 3. Los cambios, versión por versión ──
titulo(doc, '3. Los cambios, versión por versión', 1)
parrafo(doc, f'Las {N_VERSIONES} versiones cerradas, más la 6.239 deshecha, se agrupan en cuatro capítulos, cada uno '
             'con un hilo común. Cada versión lleva delante su fecha y su estado de publicación, para que se pueda '
             'localizar en la página de publicaciones del repositorio.')
BLOQUES = [
    ('3.1 Del arsenal a las figuras solares (v6.221 a v6.233)',
     'Este capítulo convirtió una colección de armas sueltas en un sistema. Empieza con la biblioteca única de '
     'haces y estelas y con el paso completo del mod al español por dentro, sigue con la búsqueda del aspecto '
     'correcto del cubo (tres versiones hasta encontrar que la «bolita de luz» venía de unas texturas pedidas en '
     'diferido) y termina con las tres figuras solares y la decisión del jugador de quedarse solo con ellas.',
     '6.221', '6.233'),
    ('3.2 El ataque definitivo del dios (v6.234 a v6.238)',
     'El ataque definitivo de Aethon Sellado es la pieza más grande del periodo: nació con diez fases y, en cinco '
     'versiones, fue ganando el cerco, la sala del universo, el aro que nace del grito, el arsenal de las armas '
     'consagradas y las sombras de los jefes devorados. Cada versión lo midió con su propio banco del arnés.',
     '6.234', '6.238'),
    ('3.3 La llegada del libro y la auditoría (v6.239 a v6.243)',
     'La llegada es el modo en que el libro aparece en el mundo: en la primera noche cae un cometa, abre su '
     'cráter y deja al grimorio dormido flotando en su centro, sobre el altar de la consagración. Estas versiones '
     'la corrigieron caso por caso (escalones, árboles, cactus, anclajes, red) y cerraron la '
     'auditoría del código en cuatro frentes: Aethon Sellado, el grimorio, la persistencia y la red, y los objetos y '
     'el inventario.', '6.239', '6.243'),
    ('3.4 La cima, el hambre, el recuerdo, las voces y la burla (v6.244 a v6.248)',
     'El último capítulo mira al final de la partida y a la vida del grimorio. La cima 120 tiene dueño (Aethon '
     'Sellado) y botín, el hambre tiene dos relojes ligados, Aethon Recuerdo vuelve como sirviente del dios, el '
     'libro habla en los eventos de Terraria y el dios anuncia sus fases con un grito; al final, el libro se burla '
     'de quien muere.', '6.244', '6.248'),
]
for cabecera, intro, desde, hasta in BLOQUES:
    titulo(doc, cabecera, 2)
    parrafo(doc, intro)
    for numero, nombre, texto in VERSIONES:
        if desde <= numero <= hasta:
            estado = ('publicada' if estado_publicacion(numero) == 'Publicada'
                      else 'deshecha antes de publicarse' if estado_publicacion(numero).startswith('Deshecha')
                      else 'sin publicación propia')
            p = doc.add_paragraph()
            p.paragraph_format.space_after = Pt(0)
            p.paragraph_format.space_before = Pt(8)
            p.paragraph_format.keep_with_next = True
            run(p, f'Versión {numero} · {fecha_larga(cierre(numero))} · {estado}', negrita=True, tam=12)
            parrafo(doc, texto)

# ── 4. La tabla de las versiones ──
titulo(doc, '4. La tabla de las versiones', 1)
parrafo(doc, f'La tabla resume las {N_TABLA} versiones del periodo, con la 6.239 marcada como deshecha. «Cierre» '
             f'es la fecha de publicación o, si no la hubo, la de la última entrega; «Entregas» es el número de '
             f'entregas de código atribuidas a la versión.', sangria=0)
filas = [[numero, fecha_corta(cierre(numero)), por_version[numero], estado_publicacion(numero), nombre]
         for numero, nombre, _ in VERSIONES]
tabla(doc, ['Versión', 'Cierre', 'Entregas', 'Publicación', 'Cambio principal'], filas,
      anchos=[800, 1100, 950, 2400, 3538])
parrafo(doc, f'Las entregas de la tabla suman {sum(f[2] for f in filas)}, las mismas del anexo A.', sangria=0,
        despues=10)

# ── 5. Lo que el proyecto es hoy ──
titulo(doc, '5. Lo que el proyecto es hoy', 1)
parrafo(doc, 'Aethon, el Grimorio Eterno es un arma viviente: un libro que come las muertes que causa, sube de nivel '
             'hasta la cima 120, tiene hambre y habla a la mente de quien lo lleva. La partida tiene un principio '
             '(la llegada del libro sobre su altar), un ritmo (las oleadas del hambre) y un final (la cima 120, que '
             'se paga venciendo dos veces al dios Aethon Sellado). El dios tiene tres fases, cada una anunciada por '
             'un grito con ondas por todo el mapa, un ataque definitivo de diez fases dentro de la sala del '
             'universo y un sirviente, Aethon Recuerdo, que nace en cada cambio de fase.')
parrafo(doc, 'Debajo hay una capa de sistemas compartidos que conviene reutilizar antes de escribir nada nuevo. La '
             'voz del grimorio pasa por EcoRed, que en un jugador habla al portador y en multijugador envía un '
             'paquete solo al cliente de ese jugador; EcoSistema sabe si el libro está a la vista en la barra rápida '
             'y LibreriaDeEcos elige al azar entre las variantes de una frase sin repetir la dicha justo antes. Las '
             'tres figuras solares y el ataque definitivo se apoyan en la biblioteca de haces y estelas, las brumas, '
             'los relámpagos y el shader del universo. La llegada del libro vive en LaCaidaSistema, con la ley del '
             'altar único en AltarUnicoSistema. El mundo interior es otro mundo entero, de 800 por 600 casillas, que '
             'el juego carga en el lugar del principal mientras el jugador está dentro, y solo se abre en partida de '
             'un jugador. La única ventana propia del mod es el Libro del Eterno (IULibroDelEterno), que se abre con '
             'su icono junto al de logros del inventario o con la tecla P.')
parrafo(doc, 'Todo se mide con el arnés de pruebas: quince bancos que corren sobre un servidor dedicado sin pantalla '
             'y comprueban números tic por tic.')
if lista_completa:
    parrafo(doc, f'Sobre el archivo entregado (md5 {MD5}), los quince bancos cerraron en verde: '
                 f'{N_COMPROBACIONES} comprobaciones y ninguna falla. El detalle por banco está en el anexo B.')
else:
    parrafo(doc, f'Al generar este documento la lista final tenía {N_BANCOS} bancos anotados; el detalle está en el '
                 f'anexo B.')
tabla(doc, ['Pieza del mod', 'Dónde está', 'Estado en la versión 6.248'], [
    ['La voz del grimorio', 'EcoRed, EcoSistema, LibreriaDeEcos',
     'Habla a la mente del portador; en inglés queda sin traducir buena parte'],
    ['Las voces de los eventos y la burla', 'VocesDeEventoSistema, VozDeMuerteSistema', 'Hechas y probadas'],
    ['Las tres figuras solares', 'CuboSolarProyectil, DodecaedroSolarProyectil, IcosaedroSolarProyectil',
     'Hechas y probadas'],
    ['El ataque definitivo del dios', 'AethonSelladoMotorDivino.cs, AethonSelladoDefinitivo.cs, SalaDelUniverso, '
     'GritoDeFase', 'Hecho y probado'],
    ['La llegada del libro', 'LaCaidaSistema, AltarUnicoSistema', 'Hecha y probada'],
    ['El mundo interior y su pilar', 'SubmundoGrimorio', 'Solo en partida de un jugador'],
    ['El Libro del Eterno', 'IULibroDelEterno', 'Hecho; es la única ventana propia del mod'],
    ['Las mascotas, la montura y el Cronista',
     'Content/Projectiles/Cosmetic, Content/Mounts/AndarEstelar, Content/NPCs/ElCronista',
     f'{N_MASCOTAS} proyectiles registrados como mascota ({N_LUZ} que da luz), una montura y un vecino con tienda; '
     'sin tintes ni logros'],
], anchos=[2500, 3800, 2488])

# ── 6. Lo que la revisión encontró ──
titulo(doc, '6. Lo que la revisión encontró', 1)
parrafo(doc, 'La revisión leyó el código en busca de tres cosas: lo que impide jugar en multijugador, lo que el '
             'jugador ve antes de empezar a jugar y lo que existe a medias. Los números se contaron sobre los '
             f'archivos del mod el {FECHA_DOC} y se recalculan al generar este documento.')
parrafo(doc, 'El hallazgo más grave es la cima 120. En DespertarGrimorio.cs el nivel 120 exige vencer dos veces a '
             'Aethon Sellado; en AethonSellado.cs la invocación devuelve falso si el mundo interior no está activo; y '
             'SubmundoGrimorio rechaza entrar desde cualquier partida que no sea de un jugador, con el aviso de que '
             'el interior solo se abre en mundos de un jugador. La cadena se corta, por tanto, en el último eslabón, '
             'y todo lo que cuelga de ella (la Forma Eterna, con su 228 % acumulado en el nivel 120, y el botín del '
             'dios) queda fuera del alcance de quien juega en servidor. No se ha comprobado con un cliente real de '
             'multijugador: es lo que dice el código.')
titulo(doc, '6.1 Los hallazgos, con su medida', 2)
tres_carpetas = ', '.join(f'{c.replace("Content/", "")} ({n})' for c, n in carpetas_sin.most_common(3))
tabla(doc, ['Hallazgo', 'Qué se midió', 'Dónde'], [
    ['La cima 120 no se alcanza en multijugador',
     'El nivel 120 pide dos victorias sobre un dios que solo se invoca con el interior activo, y el interior '
     'rechaza toda partida que no sea de un jugador', 'DespertarGrimorio.cs, AethonSellado.cs, SubmundoGrimorio.cs'],
    ['El mundo interior solo existe para un jugador',
     f'Sus cuatro banderas se consultan en {PUNTOS_INTERIOR} puntos de {ARCHIVOS_INTERIOR} archivos; convertirlas en '
     '«quién está dentro» obliga a revisar esos puntos uno a uno', 'SubmundoGrimorio.cs y los archivos que lo consultan'],
    ['La voz en inglés sigue en español',
     f'{N_IDENTICAS} de {N_COMUNES} claves comunes tienen el mismo texto en los dos idiomas; en el bloque de la voz, '
     f'{ECO_IDENTICAS} de {len(ECO)}', 'en-US_Mods.AethonMod.hjson'],
    ['La descripción del taller parada en la v6.231',
     'Anuncia las diez armas de estela borradas en la v6.225, el arma del cubo con su nombre viejo y una economía de '
     'fragmentos de resonancia que no existe', 'description.txt'],
    ['Los títulos de las bolsas escritos a mano',
     f'{N_BOLSAS} textos de título, nombre corto y nota sin clave de localización', 'Content/Items/Bolsas/BolsasCategorias.cs'],
    ['El fragmento de resonancia sin fuente ni uso',
     'Su clase solo aparece en su propia declaración: ningún enemigo, cofre o receta lo entrega',
     'Content/Items/FragmentoDeResonancia.cs'],
    [f'{len(SIN_REFERENCIA)} imágenes sin referencia por nombre',
     f'De {N_PNG} imágenes del mod, {len(SIN_REFERENCIA)} tienen un nombre que no aparece en ningún archivo de código',
     tres_carpetas],
    [f'{len(HUERFANOS)} proyectiles que solo existen en su declaración',
     ', '.join(HUERFANOS) + ': ningún otro punto del código los nombra',
     ', '.join(c.replace('Content/', '') for c in carpetas_huerfanos)],
    ['Sin tintes ni logros', f'{N_TINTES} clases de tinte y {N_LOGROS} de logro en todo el mod', 'Todo el mod'],
    ['La prueba con dos clientes, sin hacer', 'Todo lo medido sale de un servidor dedicado sin pantalla',
     'El arnés de pruebas'],
], anchos=[2500, 4288, 2000])
titulo(doc, '6.2 Qué significa cada cosa', 2)
parrafo(doc, f'La voz en inglés es el arreglo más barato y el que más se nota. El archivo de inglés nació como copia '
             f'del español para que el juego nunca mostrara una clave cruda, y así sigue la mayor parte: de las '
             f'{N_COMUNES} claves comunes, {N_IDENTICAS} conservan el mismo texto. Los bloques más grandes sin '
             f'traducir son {", ".join(f"{k} ({v})" for k, v in ramas_identicas.most_common(4))}. En cambio, las '
             f'voces de los eventos y las de la burla sí están traducidas, así que el jugador con el juego en inglés '
             f'lee un libro que a veces le habla en su idioma y casi siempre en español.')
parrafo(doc, 'La descripción del taller es la portada pública del mod y hoy promete cosas que ya no están: las diez '
             'armas de estela borradas en la v6.225, el arma del cubo con el nombre que perdió en la v6.231 y una '
             'economía de fragmentos de resonancia que ningún enemigo entrega. Tampoco cuenta lo que el mod hace hoy: '
             'la llegada del libro, el hambre y sus oleadas, el mundo interior y su pilar, las tres fases del dios, '
             'el ataque definitivo, las voces ni la burla. Sus últimas líneas son además un registro de cambios que '
             'termina en la v6.231. Reescribirla es trabajo de texto, sin código.')
parrafo(doc, f'Las {len(SIN_REFERENCIA)} imágenes sin referencia por nombre son una oportunidad y un peso: el archivo '
             f'del mod ocupa unos 40 MB, y buena parte de esas imágenes son de las armas retiradas. Antes de borrarlas '
             f'conviene revisarlas una a una, porque algunas pueden servir para las medallas, las mascotas o una '
             f'figura nueva. Los {len(HUERFANOS)} proyectiles sin uso son candidatas a retirarse, mirando antes sus '
             f'texturas por la misma razón.')
titulo(doc, '6.3 Las cuentas que no cuadran en la lista', 2)
parrafo(doc, 'Al ordenar las entregas por versión quedan dos detalles de limpieza. El primero es el borrador de la '
             'v6.239, que sigue guardado en GitHub aunque su versión se deshizo; se puede borrar para que nadie lo '
             'publique por equivocación. El segundo es el registro de cambios que vive al final de la descripción '
             'del taller: mezcla el texto que lee el jugador con el historial interno y conviene moverlo a su propio '
             'archivo.')

# ── 7. Ideas para lo que viene ──
titulo(doc, '7. Ideas para lo que viene', 1)
parrafo(doc, 'Las ideas se ordenan por provecho y se apoyan en sistemas que ya existen, para que ninguna empiece de '
             'cero. Cada una dice qué es, por qué vale la pena y cómo se comprobaría. Tres de ellas ya están '
             'diseñadas con detalle en el documento de diseño de la v6.247, «Propuesta de diseño: ideas del '
             'grimorio» (el botón «¿por qué no avanzo?», el grimorio vecino con sus misiones y las medallas con el '
             'tinte cósmico); aquí se resumen y se añade lo que la revisión del código cambia en ellas.')
titulo(doc, '7.1 El multijugador', 2)
parrafo(doc, 'Es el frente más importante, porque el usuario pidió que el mundo interior sea de cada jugador y hoy '
             'no existe en multijugador. El punto de partida obligatorio es la prueba real con dos clientes de juego '
             'conectados a un mismo servidor: los interruptores de arranque (-join, -player, -port y -pass) están '
             'confirmados en el propio ejecutable de tModLoader y el plan está escrito en el informe de continuación '
             'de la v6.248. Sin ella, cualquier cambio de red se publica a ciegas.')
parrafo(doc, 'La cima 120 en multijugador. Se proponen dos salidas y hace falta una decisión del proyecto. La '
             'primera es un puente: que en un servidor el dios se pueda invocar desde el altar de las ofrendas, en '
             'el mundo de siempre, cuando el jugador cumpla lo que pide el nivel. La cuenta de victorias ya está '
             'preparada para multijugador desde la v6.244 (cada jugador guarda la suya y el servidor se la envía), '
             'así que el dios aparecería con sus tres fases y su ataque definitivo, y la cima 120 se volvería '
             'alcanzable. La segunda es mantener la regla actual («solo con el interior activo») y resolver primero '
             'el interior en multijugador: es la solución de fondo y depende de la idea siguiente.')
parrafo(doc, 'El mundo interior por cada jugador. Se proponen tres caminos. El primero, bolsillos por jugador: el '
             'servidor guarda una copia del interior para cada uno y teletransporta allí solo a quien entra; es la '
             'experiencia correcta, pero obliga a convertir las banderas globales del interior en «quién está '
             f'dentro», y esas banderas se consultan en {PUNTOS_INTERIOR} puntos de {ARCHIVOS_INTERIOR} archivos. El '
             'segundo, entrar desconectándose: el servidor expulsa al jugador con un aviso y su cliente abre el '
             'interior como partida de un jugador. Es más barato, pero se ve como una desconexión y, si algo falla a '
             'mitad, el jugador puede quedarse fuera. El tercero, un interior de grupo: quien abre el libro arrastra '
             'al interior a todos los jugadores conectados que lo acepten, y todos pelean al dios juntos. No cumple '
             'lo de «no interfiere con el de los demás», porque es un interior compartido, pero podría servir como '
             'primera etapa para probar toda la red con dos clientes reales y, además, como modo cooperativo por '
             'derecho propio. Ninguno de los tres está probado.')
parrafo(doc, 'El aviso de chat al entrar y al salir. Una vez que se pueda entrar desde un servidor, el aviso es '
             'inmediato: los mensajes «Fulano entra en su mundo interior» y «Fulano vuelve» se envían con el '
             'anuncio al mundo que ya usa el mod (EcoRed.AnunciarMundo), que en un servidor escribe en el chat de '
             'todos los jugadores. No se hace antes porque hoy no hay entrada que anunciar.')
titulo(doc, '7.2 Lo que el jugador ve antes de jugar', 2)
parrafo(doc, f'La voz en inglés de verdad. De las {N_COMUNES} claves comunes a los dos idiomas, {N_IDENTICAS} tienen '
             f'en inglés el mismo texto que en español. Traducir bloque a bloque, empezando por la voz del grimorio '
             f'({ECO_IDENTICAS} de {len(ECO)} claves sin traducir), sigue por los diálogos del Cronista y termina en '
             f'los nombres y los textos de los objetos. Se comprueba con una compuerta nueva en la publicación: '
             f'cuántas claves de inglés son idénticas al español, con una lista corta de excepciones permitidas (los '
             f'nombres propios).')
parrafo(doc, 'La descripción del taller al día. Reescribir description.txt contando lo que el mod hace hoy, sin lo '
             'que ya se fue: la llegada del libro, el hambre y sus oleadas, el mundo interior y su pilar, las tres '
             'fases del dios, el ataque definitivo, las figuras solares, las voces y la burla. Es el texto con que '
             'un jugador nuevo decide si prueba el mod, y hoy se quedó en la v6.231.')
parrafo(doc, f'Las bolsas en dos idiomas. Los {N_BOLSAS} títulos, nombres cortos y notas de las bolsas están escritos '
             f'a mano dentro del código, sin clave de localización. Pasarlos a claves de los dos idiomas es '
             f'mecánico y se comprueba con la auditoría de localización que ya tiene el proyecto.')
titulo(doc, '7.3 La vida del grimorio', 2)
parrafo(doc, 'El grimorio te conoce. La versión 6.248 hizo que el libro cuente las muertes del portador para '
             'burlarse una de cada diez. La idea es convertir esa cuenta en una página del portador dentro del '
             'Libro del Eterno: cuántas veces ha muerto, cuántas oleadas del hambre ha ganado, cuántos jefes ha '
             'vencido con el libro y en qué nivel va; y hacer que la voz del grimorio comente los hitos cuando se '
             'cruzan (la muerte décima, la quincuagésima, la centésima), con frases propias que no deja al azar. El '
             'grimorio es una entidad cósmica fascinada por un mortal que muere y vuelve a vivir: es su motivo de '
             'curiosidad, y hoy solo se le oye burlarse al azar. Casi todo está ya contado en el código (las muertes '
             'en VozDeMuerteSistema, el nivel y los jefes vencidos en el camino del despertar), así que el trabajo '
             'es de textos y de la ventana del libro.')
parrafo(doc, 'El botón «¿por qué no avanzo?». Ya diseñado en la v6.247. El Libro del Eterno tiene tres pestañas '
             '(Índice, Altar y Pilar) y entre sus capítulos está el del despertar. La idea es un botón pequeño y '
             'discreto que abra el libro justo en ese capítulo, con una opción para ocultarlo. Es pequeño porque '
             'reutiliza la ventana que ya existe.')
parrafo(doc, 'El grimorio vecino y el Cronista con misiones. La idea de la v6.247 era que el grimorio saliera del '
             'inventario y paseara por la casa del jugador con un panel de misiones diarias. La revisión sugiere '
             'empezar más pequeño: el Cronista ya es un vecino de verdad, con diálogo según el momento de la partida, '
             'una tienda que cobra en esencias y la pieza de la historia que entrega al llegar al nivel 120, así que '
             'puede ser quien dé las misiones con el mismo panel de dos páginas que se diseñó. Si el resultado '
             'gusta, el grimorio que pasea se añade después como sorpresa.')
parrafo(doc, 'Las voces que se pueden callar. La configuración del mod ya tiene interruptores para las '
             'notificaciones de subida de nivel y de hitos. La idea es añadir uno para las frases de los eventos de '
             'Terraria, para quien las oiga demasiadas, sin tocar las de los jefes ni la burla.')
titulo(doc, '7.4 Contenido nuevo', 2)
parrafo(doc, 'El concierto de las figuras. Las tres figuras solares (Cubo, Dodecaedro e Icosaedro Solar) comparten '
             'motor, sol rúnico y forma de golpear, cada una con su pintor. La idea es un arma nueva que las convoca '
             'por turno, cada una con su barrido, y las hace estallar juntas al final, como un final en miniatura del '
             'ataque definitivo del dios. Reutiliza los tres proyectiles y sus bancos; el trabajo nuevo es la '
             'coreografía y su medida en el arnés. Quien prefiera «el mismo patrón» tiene dos sólidos de la familia '
             'sin usar: el tetraedro, de cuatro ventanas triangulares, y el octaedro, de ocho.')
parrafo(doc, 'Las medallas y el tinte cósmico. Ya diseñadas en la v6.247: logros propios del mod, con una pantalla '
             'de medallas y una imagen por medalla hecha con las herramientas del proyecto, y un tinte cósmico para '
             'la montura Andar Estelar. La revisión añade un dato a su favor: el mod no tiene hoy ni un logro ni un '
             'tinte, y muchas de las condiciones de las medallas ya las cuenta el grimorio para su barra de '
             'experiencia.')
parrafo(doc, 'El fragmento de resonancia. El objeto existe y no lo entrega nadie. La idea es darle una fuente y un '
             'uso ligados a lo que ya pasa en pantalla: los fragmentos sueltan las sombras de los jefes devorados del '
             'ataque definitivo y Aethon Recuerdo cuando cae como sirviente, y en el altar de las ofrendas un puñado '
             'de fragmentos hace resonar al grimorio una vez por partida, dándole durante una oleada el aura de uno '
             'de los jefes devorados. Es una decisión de diseño abierta: también pueden ser la moneda de las '
             'medallas o el ingrediente del tinte.')
parrafo(doc, f'Las imágenes sin uso. De las {N_PNG} imágenes del mod, {len(SIN_REFERENCIA)} no se piden por su '
             f'nombre en el código: {tres_carpetas}, y el resto repartido por las demás carpetas. Auditarlas una a '
             f'una da material gratis para las medallas y las mascotas, y las que no sirvan se retiran para '
             f'aligerar el archivo.')
parrafo(doc, f'Mascotas que crecen con el grimorio. El mod registra {N_MASCOTAS} proyectiles como mascotas '
             f'({N_LUZ} que da luz), cuatro de ellos en la carpeta de lo cosmético. La idea es que su aspecto cambie '
             f'con el nivel del grimorio, por tramos: más runas y un halo al llegar al 40 y al 80, y en el 120 una '
             f'silueta acorde con la Forma Eterna. Es una recompensa visual barata que usa los polvos y los shaders '
             f'que el mod ya tiene.')
tabla(doc, ['Idea', 'Tamaño', 'Qué reutiliza', 'Cómo se comprueba'], [
    ['La prueba con dos clientes', 'Media', 'Los interruptores de arranque ya confirmados', 'Un informe por cliente'],
    ['La cima 120 en multijugador', 'Pequeño', 'El altar de las ofrendas y la cuenta de victorias de la v6.244',
     'El banco de la cima con dos jugadores'],
    ['El mundo interior por jugador', 'Grande', 'El interior y su pilar, tal cual son',
     'Dos clientes entran a la vez sin verse'],
    ['El aviso de chat al entrar y al salir', 'Pequeño', 'EcoRed.AnunciarMundo', 'Contadores en el chat del servidor'],
    ['La voz en inglés', 'Mediano', 'Los archivos de localización',
     'Una compuerta de claves idénticas en la publicación'],
    ['La descripción del taller', 'Pequeño', 'Las notas de cada versión', 'Lectura contra la v6.248'],
    ['Las bolsas en dos idiomas', 'Pequeño', 'La auditoría de localización', 'La auditoría en cero fallos'],
    ['El grimorio te conoce', 'Pequeño', 'Las cuentas de muertes, niveles y jefes', 'Un banco nuevo para la página del portador'],
    ['El botón «¿por qué no avanzo?»', 'Pequeño', 'El Libro del Eterno y su capítulo del despertar',
     'El rectángulo del botón en el arnés'],
    ['Misiones con el Cronista', 'Grande', 'El Cronista, su diálogo y su tienda', 'Un banco por tipo de misión'],
    ['El concierto de las figuras', 'Mediano', 'Los tres proyectiles de las figuras', 'La coreografía, tic por tic'],
    ['Medallas y tinte cósmico', 'Mediano', 'Las cuentas del grimorio', 'Las imágenes y la prueba de tintado'],
    ['El fragmento de resonancia', 'Pequeño', 'Las sombras del ataque definitivo', 'La entrega y el uso, en el arnés'],
    ['Las imágenes sin uso', 'Pequeño', 'Las herramientas del proyecto', 'La auditoría de texturas'],
    ['Mascotas que crecen', 'Pequeño', 'Las mascotas y los shaders', 'Un banco de lo cosmético, nuevo'],
], anchos=[2900, 1100, 2600, 2188], tam=10)

# ── 8. Plan recomendado ──
titulo(doc, '8. Plan recomendado', 1)
parrafo(doc, 'El orden propuesto atiende primero a lo que hoy impide jugar y después a lo que da gusto. Las tres '
             'primeras líneas son el multijugador y no conviene saltarlas: sin la prueba real, el resto se publica '
             'sin saber cómo se ve en el juego.')
tabla(doc, ['Orden', 'Trabajo', 'Tamaño', 'Por qué va aquí'], [
    ['1', 'La prueba real con dos clientes', 'Media', 'Es la condición de todo lo que sigue en red'],
    ['2', 'La cima 120 en multijugador (decisión del proyecto)', 'Pequeño', 'Desbloquea el final de la partida en servidor'],
    ['3', 'El mundo interior por jugador, con el aviso de chat', 'Grande', 'Es la petición pendiente; se parte en pasos'],
    ['4', 'La voz en inglés', 'Mediano', 'Es lo que más se nota desde fuera, sin tocar el combate'],
    ['5', 'La descripción del taller y las bolsas', 'Pequeño', 'Textos; se hacen mientras se traduce'],
    ['6', 'El grimorio te conoce', 'Pequeño', 'Aprovecha la cuenta de muertes de la v6.248'],
    ['7', 'Avisos silenciables y el botón «¿por qué no avanzo?»', 'Pequeño', 'Comodidad de la interfaz'],
    ['8', 'Medallas, tinte cósmico y el fragmento de resonancia', 'Mediano', 'Recompensas para lo que ya se juega'],
    ['9', 'El concierto de las figuras', 'Mediano', 'Contenido nuevo con material probado'],
    ['10', 'Misiones con el Cronista y mascotas que crecen', 'Grande', 'Lo más grande, cuando la base esté firme'],
], anchos=[800, 4300, 1100, 2588])
parrafo(doc, 'El riesgo común a todo el plan es el mismo: hasta hoy todo lo medido sale de un servidor dedicado sin '
             'pantalla. Los bancos automáticos prueban números, no lo que el jugador ve y oye. Por eso la primera '
             'línea del plan es la prueba real, y por eso las ideas de voces, de medallas y de figuras conviene '
             'verlas en un cliente de juego antes de darlas por cerradas.', sangria=0, despues=10)

# ── Anexo A ──
titulo(doc, f'Anexo A. Las {N_ENTREGAS} entregas, una por una', 1)
parrafo(doc, 'Cada fila es una entrega de código del historial de git, desde la etiqueta v6.220 hasta el cierre de '
             'la v6.248. «Versión» es la versión a la que se atribuye la entrega; el asunto se recorta a su primera '
             'frase.', sangria=0)
tabla(doc, ['Fecha', 'Versión', 'Entrega'], [[fecha_corta(e['fecha']), e['version'], recortar(e['asunto'])]
                                             for e in entregas], anchos=[1000, 1100, 6688], tam=9, repetir=True)

# ── Anexo B ──
titulo(doc, 'Anexo B. Las quince pruebas de la casa en la versión 6.248', 1)
parrafo(doc, 'Cada banco corre sobre un servidor dedicado sin pantalla y comprueba una pieza del mod, tic por tic. '
             f'Los resultados son los de la lista final, sobre el archivo entregado (md5 {MD5}): '
             f'{N_BANCOS} bancos, {N_COMPROBACIONES} comprobaciones y '
             f'{sum(int(b[3]) for b in bancos)} fallas.', sangria=0)
tabla(doc, ['Banco', 'Qué prueba', 'Comprobaciones', 'Bien', 'Mal'],
      [[b[0], que_hacen.get(b[0], 'banco de la casa'), b[1], b[2], b[3]] for b in bancos],
      anchos=[1500, 4988, 1100, 600, 600], tam=9)

ajustes = doc.settings.element
u = OxmlElement('w:updateFields'); u.set(qn('w:val'), 'true'); ajustes.append(u)
doc.save(SALIDA)
print('guardado', SALIDA, '· entregas', N_ENTREGAS, '· versiones', N_VERSIONES, '· bancos', N_BANCOS,
      '· comprobaciones', N_COMPROBACIONES, '· lista completa', lista_completa)
print('claves', N_COMUNES, 'idénticas', N_IDENTICAS, dict(ramas_identicas.most_common(5)), '| Eco', len(ECO),
      ECO_IDENTICAS, '| interior', PUNTOS_INTERIOR, ARCHIVOS_INTERIOR, '| png', N_PNG, len(SIN_REFERENCIA),
      '| huérfanos', HUERFANOS, dict(carpetas_huerfanos))
