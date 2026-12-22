#!/usr/bin/env python3
"""genera_diseno_v6247.py — Propuesta de diseño de las ideas del grimorio (docx, español).
Portada oscura (receta R1 del sistema de diseño), índice con numeración romana, cuerpo con
Times New Roman 12 pt negro alineado a la izquierda, interlineado 1,3, tablas de líneas horizontales."""
import copy
from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_BREAK
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Pt, RGBColor, Twips

SALIDA = '/home/z/my-project/download/Propuesta-de-diseno-ideas-del-grimorio.docx'
FUENTE = 'Times New Roman'
NEGRO = RGBColor(0, 0, 0)
GRIS = RGBColor(0x60, 0x60, 0x60)
AZUL = RGBColor(0x1A, 0x23, 0x30)
COBRE = 'D4875A'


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


def parrafo(doc, texto, alineacion=WD_ALIGN_PARAGRAPH.LEFT, despues=6, sangria=0):
    p = doc.add_paragraph()
    p.alignment = alineacion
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


def lista(doc, elementos):
    for e in elementos:
        p = doc.add_paragraph()
        p.paragraph_format.space_after = Pt(4)
        p.paragraph_format.line_spacing = 1.3
        p.paragraph_format.left_indent = Twips(420)
        p.paragraph_format.first_line_indent = Twips(-280)
        run(p, '•  ' + e)


def tabla(doc, cabecera, filas, anchos=None):
    t = doc.add_table(rows=1, cols=len(cabecera))
    t.style = 'Table Grid'
    t.alignment = WD_TABLE_ALIGNMENT.CENTER
    for i, c in enumerate(cabecera):
        celda = t.rows[0].cells[i]
        sombrear(celda, COBRE)
        celda.text = ''
        p = celda.paragraphs[0]
        p.paragraph_format.space_after = Pt(0)
        run(p, c, negrita=True, color=RGBColor(0xFF, 0xFF, 0xFF), tam=10.5)
    for fila in filas:
        celdas = t.add_row().cells
        for i, c in enumerate(fila):
            celdas[i].text = ''
            p = celdas[i].paragraphs[0]
            p.paragraph_format.space_after = Pt(0)
            p.paragraph_format.line_spacing = 1.15
            run(p, c, tam=10.5)
    if anchos:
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

# ── Portada (receta R1: fondo oscuro, texto a la izquierda, filete de cobre) ──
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
run(p, 'Propuesta de diseño', negrita=True, color=RGBColor(0xFF, 0xFF, 0xFF), tam=36)
p = celda.add_paragraph(); p.paragraph_format.space_after = Pt(6); p.paragraph_format.line_spacing = 1.1
run(p, 'de las ideas del grimorio', negrita=True, color=RGBColor(0xFF, 0xFF, 0xFF), tam=36)
p = celda.add_paragraph(); p.paragraph_format.space_after = Pt(40)
run(p, 'Qué se hizo, qué se diseñó y qué se descartó tras revisar el proyecto completo', color=RGBColor(0xB0, 0xB8, 0xC0), tam=14)
for linea in ('Versión del mod: 6.247  ·  Terraria con tModLoader 2026.09.3.1',
              'Documento de diseño interno  ·  Rama de trabajo wip/v6.240',
              'Fecha: 22 de diciembre de 2026'):
    p = celda.add_paragraph(); p.paragraph_format.space_after = Pt(4); p.paragraph_format.left_indent = Twips(200)
    pb = OxmlElement('w:pBdr'); izq = OxmlElement('w:left')
    izq.set(qn('w:val'), 'single'); izq.set(qn('w:sz'), '8'); izq.set(qn('w:color'), COBRE); izq.set(qn('w:space'), '12')
    pb.append(izq); p._p.get_or_add_pPr().append(pb)
    run(p, linea, color=RGBColor(0x90, 0x98, 0x9F), tam=12)

# ── Índice (sección propia, números romanos) ──
s_indice = doc.add_section(WD_SECTION.NEW_PAGE)
s_indice.page_width, s_indice.page_height = Twips(11906), Twips(16838)
s_indice.top_margin = s_indice.bottom_margin = Twips(1440)
s_indice.left_margin, s_indice.right_margin = Twips(1701), Twips(1417)
numeracion(s_indice, 'upperRoman', 1)
p = s_indice.footer.paragraphs[0]; p.alignment = WD_ALIGN_PARAGRAPH.CENTER
campo(p, ' PAGE \\* ROMAN \\* MERGEFORMAT ')
p = doc.add_paragraph(); p.alignment = WD_ALIGN_PARAGRAPH.CENTER
p.paragraph_format.space_before = Pt(24); p.paragraph_format.space_after = Pt(18)
run(p, 'Índice', negrita=True, tam=16)
p = doc.add_paragraph()
campo(p, ' TOC \\o "1-2" \\h \\z \\u ')
p = doc.add_paragraph()
run(p, 'El índice se calcula con un campo de Word. Si los números de página no aparecen, pulsa con el botón derecho sobre él y elige «Actualizar campo».', cursiva=True, color=GRIS, tam=9)

# ── Cuerpo (números arábigos desde 1) ──
cuerpo = doc.add_section(WD_SECTION.NEW_PAGE)
numeracion(cuerpo, 'decimal', 1)
p = cuerpo.footer.paragraphs[0]; p.alignment = WD_ALIGN_PARAGRAPH.CENTER
campo(p, ' PAGE \\* arabic \\* MERGEFORMAT ')
cp = cuerpo.header.paragraphs[0]; cp.alignment = WD_ALIGN_PARAGRAPH.RIGHT
run(cp, 'Aethon, el Grimorio Eterno · Propuesta de diseño', color=GRIS, tam=9)

titulo(doc, '1. Resumen ejecutivo', 1)
parrafo(doc, 'Este documento recoge el resultado de revisar el proyecto completo de Aethon, el Grimorio Eterno tras las ocho ideas propuestas en el informe de la versión 6.245. Dos de ellas ya están dentro del mod y probadas en la versión 6.247: el grimorio habla cuando empieza un evento propio de Terraria (idea 1) y el dios Aethon Sellado anuncia cada fase con un grito cuyas ondas expansivas recorren todo el mapa (idea 4). Tres ideas quedan diseñadas aquí con el código real delante, listas para programarse en las próximas versiones: el botón «¿por qué no avanzo?» (idea 2), el grimorio como vecino con un panel de misiones diarias (idea 3) y las medallas con el tinte cósmico para la montura (idea 6).', sangria=480)
parrafo(doc, 'Las tres ideas restantes se descartan por decisión expresa del proyecto y no se tocan: el modo ascenso, porque el pilar del mundo interior ya endurece a cada jefe por niveles (idea 5); el hambre como decisión, porque el hambre no es una decisión sino el requisito para usar el poder del grimorio (idea 7); y los iconos de estado sobre el jugador, porque el mod ya avisa del hambre con el sprite errático del libro, el ojo de otro color y un mensaje en el chat (idea 8). Al final se añaden ideas nuevas que salieron de leer el código: una de ellas es un defecto real que conviene arreglar cuanto antes, porque el bloque de voz en inglés sigue escrito en español en 59 de sus 79 claves.', sangria=480)

titulo(doc, '2. Estado del proyecto: lo que tiene y lo que falta', 1)
parrafo(doc, 'El mod se apoya en una capa de sistemas compartidos que ya están probados y que conviene reutilizar en vez de volver a escribir. La voz del grimorio pasa por EcoRed, que en un solo jugador habla directamente al portador del libro y en multijugador envía un paquete al servidor para que cada cliente oiga lo mismo; EcoSistema sabe si el jugador lleva el libro a la vista en la barra rápida, y LibreriaDeEcos elige al azar entre las variantes de una misma frase. Los efectos de pantalla (destello, sacudida y viñeta) están en Pantalla, los relámpagos en LibreriaDeTormentas, el registro de fallos y avisos en RegistroSistema, y el dios tiene su propio motor de fases en AethonSelladoMotorDivino, con un cine de bruma al entrar en cada fase y con la vida y la fase sincronizadas por red para que los clientes vean lo mismo que el servidor.', sangria=480)
parrafo(doc, 'Lo que falta no es tanto contenido como acabado. La prueba real con dos clientes de juego conectados a un mismo servidor sigue pendiente: todo lo que se ha medido hasta ahora salió de un servidor dedicado sin pantalla y de bancos automáticos, que comprueban números pero no lo que el jugador ve. El bloque de voz del idioma inglés no está traducido, hay un objeto en el código que no se obtiene de ninguna manera, el grimorio no tiene una tecla propia ni una opción para ocultar sus avisos, hay texturas en la carpeta que ningún código dibuja, y el mundo interior solo funciona en un jugador. La tabla siguiente resume el estado de cada pieza que tocan las ideas de este documento.', sangria=480)
tabla(doc, ['Pieza del mod', 'Estado en la versión 6.247', 'Qué le falta'],
      [['La voz del grimorio (EcoRed, EcoSistema, LibreriaDeEcos)', 'Probada en servidor dedicado y en red',
        'Traducir el bloque de voz al inglés (59 de 79 claves siguen en español)'],
       ['Los eventos de Terraria (VocesDeEventoSistema)', 'Hecho y probado (banco eventos247, 81 comprobaciones)',
        'Ver las frases en un cliente real con dos jugadores'],
       ['El grito de fase (GritoDeFase)', 'Hecho y probado (banco grito247, 10 comprobaciones)',
        'Ver las ondas dibujadas en un cliente real'],
       ['El hambre del grimorio', 'Hecho: dos relojes ligados, aviso con el sprite y el ojo',
        'Nada: no se toca por decisión del proyecto'],
       ['El pilar del mundo interior (SubmundoGrimorio)', 'Hecho: endurece a cada jefe por niveles',
        'Nada: no se toca; en multijugador cada jugador debería poder entrar'],
       ['La barra de experiencia bajo la barra rápida', 'Dibujada por el mod; no tiene botón de ayuda',
        'El botón «¿por qué no avanzo?» (idea 2)'],
       ['La montura del mod', 'Dibujada con su color propio',
        'Un tinte cósmico con el shader del universo (idea 6)']],
      anchos=[3400, 3600, 2400])

titulo(doc, '3. Ideas descartadas por decisión del proyecto', 1)
parrafo(doc, 'Las tres ideas siguientes se leyeron con el código delante y se dejan tal cual están. No se propone ningún cambio sobre ellas en este documento, y se anotan aquí para que ninguna versión futura las reabra por equivocación.', sangria=480)
titulo(doc, '3.1 El modo ascenso (idea 5)', 2)
parrafo(doc, 'La idea proponía un modo de ascenso que endureciera a los jefes por niveles. El proyecto ya tiene esa mecánica en el pilar del mundo interior, que sube a cada jefe por niveles, así que añadirla de nuevo sería duplicar algo que existe. El pilar se miró para entender cómo funciona, pero no se tocó en absoluto: es una pieza delicada y el encargo explícito fue no modificarla para no romperla. Cualquier trabajo futuro que necesite cambiar cómo se endurece un jefe debe partir del pilar y no de un sistema nuevo.', sangria=480)
titulo(doc, '3.2 El hambre como decisión (idea 7)', 2)
parrafo(doc, 'La idea proponía que el jugador decidiera cuándo alimentar al grimorio como una elección estratégica. El proyecto lo ve al revés: el hambre no es una decisión, es el requisito para usar el poder del grimorio. Por eso no se ejecuta. El sistema actual, probado en el banco hambre245, mantiene dos relojes ligados (el porcentaje que ve el jugador y el reloj interno de probabilidad) y el libro recupera saciedad al ganar una oleada. Cada grimorio tiene su propia hambre, su propia barra y sus propios requisitos por jugador, y así se queda.', sangria=480)
titulo(doc, '3.3 Los iconos de estado sobre el jugador (idea 8)', 2)
parrafo(doc, 'La idea proponía iconos flotantes que avisaran del estado del grimorio. El mod ya tiene un sistema para saber cuándo el grimorio tiene hambre: el sprite del libro se vuelve errático, su ojo cambia de color y, además, el mod avisa en el chat. Añadir iconos encima sería repetir el aviso por tercera vez y ensuciar la pantalla. Lo que sí conviene, y se recoge en la idea 2, es que el jugador pueda consultar el estado cuando quiera desde la interfaz, sin depender de que el aviso le haya sorprendido.', sangria=480)

titulo(doc, '4. Idea 1: el grimorio habla en los eventos de Terraria (hecho en la versión 6.247)', 1)
parrafo(doc, 'El grimorio ya hablaba en algunos momentos, como en los jefes o al seleccionar un arma, y el proyecto pidió que faltara al menos una frase por cada evento propio de Terraria, sin añadir muchas más para no resultar molesto. La versión 6.247 lo implementa en el sistema VocesDeEventoSistema: cuando un evento arranca y el jugador lleva el grimorio a la vista en la barra rápida, el libro dice una frase corta, una sola vez por evento aunque dure toda la noche. Hay frases para la luna de sangre, el eclipse, la luna de calabaza, la luna gélida, la lluvia de slime, la lluvia ordinaria, las cuatro invasiones (gobelinos, legión de escarcha, piratas y marcianos) y los pilares del Apocalipsis Lunar: veintiocho frases en español y en inglés, con dos o tres variantes por evento para que no suene igual cada vez.', sangria=480)
parrafo(doc, 'Tres reglas evitan que el libro se vuelva pesado. La lluvia ordinaria, que es el evento más frecuente del juego, solo habla una de cada tres veces. Si dos eventos empiezan a la vez, las frases salen espaciadas un segundo, para que no se monten una sobre otra. Y dentro del mundo interior el sistema calla, porque allí manda la voz propia del grimorio. El sistema también respeta las reglas del propio juego, comprobadas una a una en el servidor de pruebas: el eclipse solo existe de día, las lunas solo existen de noche, y la luna de calabaza apaga la de sangre en cada tic. El banco eventos247 encendió los doce eventos del juego y comprobó que cada uno se detecta y se dice una sola vez, que no se repite mientras dura, que sin el libro a la vista no se habla y que las veintiocho frases tienen texto.', sangria=480)
parrafo(doc, 'El trabajo que queda es pequeño: ver las frases en un cliente real de juego con dos jugadores, porque el servidor de pruebas no tiene pantalla y solo comprueba que la frase se envía, no cómo se lee.', sangria=480)

titulo(doc, '5. Idea 4: el grito de cambio de fase (hecho en la versión 6.247)', 1)
parrafo(doc, 'El proyecto pidió que el jefe identificara el cambio de fase con un grito y ondas expansivas que ocuparan todo el mapa, con efectos visuales que salieran del jefe, más poderosos en cada una de sus tres fases. La versión 6.247 lo implementa en GritoDeFase, enganchado al motor del dios. Al nacer el dios suena el primer grito; al entrar en la fase 2 y en la fase 3 suenan los otros dos. Cada grito lanza ondas desde el centro del cuerpo del dios hacia afuera a 200 píxeles por tic, con relámpagos durante 24 tics, polvo dorado, un destello en pantalla, una sacudida y un cierre de viñeta.', sangria=480)
tabla(doc, ['Fase', 'Ondas', 'Retraso entre ondas (tics)', 'Tamaño relativo', 'Color'],
      [['Fase 1 (al nacer)', '2', '0 y 14', '1,00 y 0,45', 'Dorado'],
       ['Fase 2 (al 66 % de la vida)', '3', '0, 12 y 26', '1,00, 0,80 y 0,45', 'Violeta'],
       ['Fase 3 (al 33 % de la vida)', '4', '0, 10, 22 y 38', '1,15, 1,00, 0,80 y 0,50', 'Carmesí']],
      anchos=[2900, 1000, 2400, 2200, 1000])
parrafo(doc, 'Cada onda que alcanza al jugador repite la sacudida, el destello y la viñeta, y el rugido se reproduce una sola vez por fase, con un tono más grave en cada fase (0,25 en la primera y 0,15 menos por fase). El dibujo se hace en una capa propia, después de que el juego dibuja las baldosas, para que las ondas pasen por encima del terreno. Cuando la onda ya es más grande que la pantalla se dibuja el círculo completo; cuando todavía cabe, se dibuja solo el arco que el jugador ve, calculado con la ley de los cosenos. En el mundo más grande (8400 por 2400 baldosas) las ondas cubren el mapa en 720 tics como máximo, unos doce segundos. El grito suena una sola vez por fase, también para un jugador que se conecta a mitad de pelea, porque la fase le llega por red y el cliente repite el grito si la fase que recibe es más alta que la que ya había visto. En el servidor dedicado, sin pantalla, el sistema no dibuja nada.', sangria=480)
parrafo(doc, 'El banco grito247 comprobó el nacimiento del grito, su repetición en las fases 2 y 3, que no se repite aunque la pelea siga, y la geometría de las ondas en el mundo pequeño y en el grande. Lo que no se puede comprobar sin un cliente real es el aspecto: que las ondas se vean nítidas y que el arco visible se dibuje bien.', sangria=480)

titulo(doc, '6. Idea 2: el botón «¿por qué no avanzo?»', 1)
parrafo(doc, 'El problema que resuelve es real: el grimorio sube por niveles y el jugador, en ocasiones, no sabe por qué la barra de experiencia no avanza. El proyecto pidió un botón en la interfaz, que también pudiera ocultarse, y preguntó dónde ponerlo. La propuesta es colocarlo al final de la barra de experiencia que el mod dibuja bajo la barra rápida, pegado a su borde derecho, con el aspecto de un pequeño signo de interrogación del mismo color que la barra. Es el sitio donde el jugador ya mira cuando la barra no se mueve, y no tapa ninguna ranura de la barra rápida.', sangria=480)
parrafo(doc, 'Al pulsarlo se abre la misma hoja de estado que ya abre el icono del libro, pero situada en la sección que explica los requisitos del nivel actual: qué falta (enemigos de cierto tipo, una cantidad de esencia o un jefe todavía sin vencer), cuánto se lleva de cada requisito y qué se recomienda hacer a continuación. El texto se escribe en los dos idiomas con las claves de localización del mod y se calcula con los mismos datos que ya usa la barra, de modo que no hay dos versiones de la verdad. La hoja se cierra con el mismo botón, con la tecla de escape o al volver a pulsar el libro.', sangria=480)
parrafo(doc, 'Para que el botón pueda ocultarse se añade una opción en la pantalla de ajustes del mod, «Mostrar el botón de ayuda de la barra», activada por defecto y guardada por jugador. El estado del botón (visible, oculto, pulsado) se guarda en el mismo archivo de ajustes que ya usa el mod para sus demás preferencias. El arnés de pruebas puede comprobar el botón sin pantalla: se simula el puntero sobre su rectángulo, se comprueba que la hoja se abre y que, con la opción apagada, el rectángulo ya no se dibuja.', sangria=480)
tabla(doc, ['Elemento', 'Dónde se toca', 'Qué hay que crear'],
      [['El botón al final de la barra de experiencia', 'El sistema que dibuja la barra bajo la barra rápida',
        'Un rectángulo pulsable con su textura y su posición calculada'],
       ['La hoja de «por qué no avanzo»', 'La hoja de estado del grimorio que ya existe',
        'La sección de requisitos del nivel actual, con los textos en los dos idiomas'],
       ['La opción para ocultarlo', 'La pantalla de ajustes del mod',
        'Un interruptor guardado por jugador'],
       ['Las pruebas', 'El arnés de la casa',
        'Un banco nuevo: botón visible, botón pulsado, opción apagada']],
      anchos=[3000, 3300, 3100])

titulo(doc, '7. Idea 3: el grimorio como vecino y sus misiones diarias', 1)
parrafo(doc, 'La idea original era un panel de misiones diarias. Revisado el proyecto, el panel gana mucho si lo entrega el propio grimorio convertido en personaje: cuando detecta que el jugador está dentro de una casa, sale del inventario y pasea por ella como un vecino más, con sus propios diálogos, independientes de los del Cronista. Si el jugador lo ataca, el libro se teletransporta encima de él y contraataca con los ataques que ya tiene el grimorio. Sus diálogos serían a veces glitchados, con palabras sueltas y conocimientos que el jugador no puede leer, porque lo que el grimorio diría de verdad es lo que diría una entidad cósmica curiosa ante un ser que muere y vuelve a vivir: la inmortalidad del jugador le resulta inquietante y fascinante a partes iguales.', sangria=480)
parrafo(doc, 'La detección de la casa puede apoyarse en lo que el juego ya considera una vivienda: el mod comprueba si el jugador está dentro de una habitación válida (paredes, luz, puerta y tamaño suficientes) con las mismas comprobaciones que usa el juego para alojar a sus vecinos. El grimorio se crea como un personaje nuevo, sin hueco de vivienda reservado, y vuelve al inventario cuando el jugador sale de la casa o cierra el panel. Sus diálogos se escriben en los dos idiomas con las claves de localización del mod y se eligen al azar entre variantes normales y variantes glitchadas.', sangria=480)
titulo(doc, '7.1 El panel de misiones', 2)
parrafo(doc, 'El panel usa la textura del libro de información y se abre como un libro abierto de dos páginas. La página izquierda es la de las misiones diarias: tres misiones por día de juego, cada una con su recompensa en oro y en esencias de lo eterno y, al completarlas las tres, una recompensa extra: un cofre misterioso con su propio sistema de azar, con una tabla de botín separada de la de los jefes para poder ajustarla sin tocar lo demás. La página derecha es la de la idea 2: el «¿por qué no avanzo?», con los requisitos del nivel actual y su progreso. El panel se cierra con la tecla de escape o al pulsar de nuevo al grimorio.', sangria=480)
titulo(doc, '7.2 El monstruo de la misión', 2)
parrafo(doc, 'Las misiones son de caza: hay que matar a cierto enemigo que el jugador debe encontrar en el mapa. Al aceptar la misión, el enemigo se coloca en un punto del mapa y el panel indica la dirección y la distancia, sin revelar la posición exacta. Es un monstruo común con vida considerable, contagiado por la esencia de lo eterno, y por eso lleva el mismo aura que los monstruos de la oleada del hambre. Usa los sistemas que el mod ya tiene: ataques nuevos con el sistema de estelas, las brumas, los relámpagos y el shader del universo. Al morir suelta la recompensa y la misión se da por cumplida para todos los jugadores que la hayan aceptado.', sangria=480)
parrafo(doc, 'Algunas misiones son más duras: en lugar de un monstruo común, el objetivo es un jefe básico que vaga por una zona del mapa. Ese jefe se refuerza con una inteligencia nueva que toma como base la del modo maestro (o la más compleja que el mod tenga para ese jefe) y le añade una versión de combate con ataques nuevos y efectos visuales nuevos, usando todas las librerías del mod. También está contaminado por la esencia de lo eterno y lleva el aura de la oleada del hambre. Este jefe de misión ignora las condiciones del jefe original: puede aparecer de día o de noche, en cualquier bioma o zona y sin restricciones. Cada jefe refuerzado se programa por separado y se prueba con su propio banco del arnés antes de entrar en la tabla de misiones.', sangria=480)
tabla(doc, ['Elemento', 'Dónde se toca', 'Qué hay que crear'],
      [['El grimorio vecino', 'Los personajes del mod (el Cronista es el modelo a seguir)',
        'Un personaje nuevo con diálogos propios, normales y glitchados'],
       ['La detección de la casa', 'El sistema del grimorio',
        'La comprobación de vivienda válida y el cambio de forma libro-vecino'],
       ['El panel de misiones', 'La interfaz del grimorio',
        'El libro de dos páginas con la textura del libro de información'],
       ['Las misiones diarias', 'Sistema nuevo',
        'La tabla de misiones, el calendario por día de juego y el botín'],
       ['El cofre misterioso', 'Sistema nuevo',
        'La tabla de azar propia, separada de la de los jefes'],
       ['El monstruo de la misión', 'Los enemigos del mod y la oleada del hambre',
        'El monstruo contagiado, su colocación en el mapa y sus ataques con estelas'],
       ['El jefe de la misión', 'La inteligencia de cada jefe',
        'La versión de combate nueva, sin condiciones de hora ni bioma']],
      anchos=[2800, 3400, 3200])

titulo(doc, '8. Idea 6: las medallas y el tinte cósmico', 1)
parrafo(doc, 'Las medallas son los logros del mod. El proyecto pidió más detalle sobre cómo mejorar la idea y qué hacer. La propuesta es un sistema de logros propio, porque el juego no permite añadir logros a su lista oficial, con una pantalla de medallas dentro del grimorio. Cada medalla tiene un nombre, una descripción, una imagen y una recompensa pequeña. Las imágenes se hacen con las herramientas de la carpeta tools del proyecto (la forja o el taller), con el mismo estilo que el resto de texturas del mod, para que no desentonen.', sangria=480)
parrafo(doc, 'Las medallas se organizan en tres grupos. El grupo del camello recorre la historia del grimorio: obtener el libro, alimentarlo por primera vez, despertar al dios y vencerlo. El grupo del cazador cuenta las hazañas: vencer a cada jefe del mod, completar misiones diarias seguidas y abrir un número de cofres misteriosos. El grupo de lo eterno reúne las rarezas: revivir un número de veces sin soltar el grimorio, sobrevivir a una oleada del hambre sin recibir daño o encontrar un fragmento de resonancia. La mayoría de esas condiciones ya se pueden detectar con los contadores que el mod lleva para la barra de experiencia y para el hambre, de modo que la mayor parte del trabajo es de diseño y de imágenes, no de código nuevo.', sangria=480)
parrafo(doc, 'El tinte cósmico para la montura es un objeto de tinte nuevo, con un shader propio que dé la sensación de un horror cósmico todopoderoso y abrumador, quizá aprovechando el shader del universo que el mod ya tiene. En tModLoader un tinte nuevo se define como un objeto de tinte que se enlaza a un shader de armadura, y el color se aplica al dibujar la pieza tintada. Antes de programarlo hay que investigar cómo se tiñe la montura, porque la montura no pasa por el hueco de tinte de la armadura: la primera tarea de esta idea es una prueba pequeña de tintado sobre la montura, y solo si funciona se hace el shader completo. El tinte se obtiene como recompensa de una medalla del grupo de lo eterno.', sangria=480)
tabla(doc, ['Elemento', 'Dónde se toca', 'Qué hay que crear'],
      [['El sistema de medallas', 'Sistema nuevo, apoyado en los contadores del grimorio',
        'La lista de medallas con nombre, descripción, imagen y recompensa'],
       ['La pantalla de medallas', 'La interfaz del grimorio',
        'La pantalla con las medallas obtenidas y las pendientes, en los dos idiomas'],
       ['Las imágenes', 'Las herramientas de la carpeta tools del proyecto',
        'Una imagen por medalla, en el estilo del mod'],
       ['El tinte cósmico', 'Los objetos del mod y el shader del universo',
        'El objeto de tinte, su shader y la prueba de tintado sobre la montura']],
      anchos=[2800, 3600, 3000])

titulo(doc, '9. Ideas nuevas tras revisar el proyecto', 1)
parrafo(doc, 'Leer el código completo del mod sacó a la luz mejoras y pequeños defectos que no estaban en la lista original. Se ordenan por provecho: la primera es un defecto que conviene arreglar cuanto antes.', sangria=480)
lista(doc, [
    'Traducir el bloque de voz al inglés. En el archivo de localización en inglés, 59 de las 79 claves de la voz del grimorio siguen escritas en español: un jugador con el juego en inglés lee frases en español.',
    'Dar uso al fragmento de resonancia. El objeto existe en el código pero no lo suelta ningún enemigo ni ningún cofre; puede ser la recompensa de una medalla o el ingrediente del tinte cósmico.',
    'Una tecla propia para el grimorio. El libro se abre desde su icono; añadir una tecla configurable en los ajustes del mod lo haría más cómodo.',
    'Una opción para ocultar los avisos del grimorio. El jugador podría silenciar las frases de evento sin renunciar a las de los jefes.',
    'Revisar las texturas sin usar. Hay imágenes en la carpeta del mod que ningún código dibuja: o se aprovechan para las medallas y las misiones, o se retan para aligerar el archivo.',
    'La voz de la muerte. El grimorio no comenta las veces que el jugador ha muerto y ha revivido; es su motivo principal de curiosidad y encaja con la idea 3.',
    'El mundo interior en multijugador. Hoy solo funciona en un jugador; permitir que cada jugador entre por su cuenta cerraría una de las mayores diferencias entre los dos modos de juego.',
    'La montura con cuentakilómetros. Llevar la cuenta de la distancia recorrida y la velocidad máxima daría dos medallas más del grupo del cazador sin programar nada nuevo.',
])
parrafo(doc, 'De esta lista, la traducción del bloque de voz es la más rentable: no cambia ninguna mecánica, se comprueba con la auditoría de localización que ya tiene el proyecto y afecta a todo jugador con el juego en inglés. Las demás son pequeñas por separado y se pueden repartir entre las próximas versiones.', sangria=480)

titulo(doc, '10. Plan de trabajo y riesgos', 1)
parrafo(doc, 'El orden propuesto empieza por lo barato y lo seguro. La versión siguiente traduce el bloque de voz y añade la tecla y la opción para ocultar avisos: son tres cambios pequeños que no tocan el combate. Después viene el botón «¿por qué no avanzo?» (idea 2), que reutiliza la hoja de estado que ya existe, y a continuación el sistema de medallas (idea 6), que se apoya en los contadores que el mod ya lleva. El grimorio vecino y sus misiones (idea 3) van al final porque es la idea más grande: un personaje nuevo, un panel, un calendario, un cofre con azar y un monstruo o jefe por misión.', sangria=480)
tabla(doc, ['Orden', 'Trabajo', 'Tamaño', 'Riesgo principal y cómo se controla'],
      [['1', 'Traducción de la voz, tecla del grimorio, opción de ocultar avisos', 'Pequeño',
        'Ninguno de combate; se comprueba con la auditoría de localización'],
       ['2', 'Botón «¿por qué no avanzo?» (idea 2)', 'Pequeño',
        'Que el botón tape la barra; se comprueba su rectángulo en el arnés'],
       ['3', 'Medallas y pantalla de medallas (idea 6)', 'Mediano',
        'Las imágenes; se hacen con las herramientas del proyecto'],
       ['4', 'Prueba de tintado de la montura y tinte cósmico (idea 6)', 'Mediano',
        'Que la montura no acepte el tinte; primero la prueba, luego el shader'],
       ['5', 'El grimorio vecino y el panel de misiones (idea 3)', 'Grande',
        'Su tamaño; se parte en vecino, panel, misiones y monstruo'],
       ['6', 'Los jefes de misión (idea 3)', 'Grande',
        'Cada jefe se refuerza y se prueba por separado con su propio banco']],
      anchos=[800, 3600, 1200, 3600])
parrafo(doc, 'El riesgo común a todo el plan es la prueba que sigue pendiente: la del servidor con dos clientes de juego reales. Los bancos automáticos ya han demostrado que los números cuadran en un servidor sin pantalla, pero no cómo se ve y se oye el mod en el juego. Antes de programar el grimorio vecino conviene ejecutar esa prueba, porque sus diálogos y su panel son justo la clase de contenido que solo un jugador puede juzgar.', sangria=480)

titulo(doc, 'Anexo A. Dónde está cada cosa en el código', 1)
tabla(doc, ['Qué', 'Archivo o nombre en el código'],
      [['La voz del grimorio', 'EcoRed (HablarAlPortador), EcoSistema (TieneLibroVisible), LibreriaDeEcos (ElegirClave)'],
       ['Las frases de los eventos de Terraria', 'VocesDeEventoSistema, con las claves Eco.Evento en los dos archivos de localización'],
       ['El grito de fase y sus ondas', 'GritoDeFase, enganchado en AethonSelladoMotorDivino (DetonarElGrito) y en AethonSellado'],
       ['Las fases del dios', 'AethonSelladoMotorDivino (EntrarCineFase, ReceiveExtraAI) y el cine de bruma'],
       ['Los efectos de pantalla y los relámpagos', 'Pantalla (Flash, Sacudir, Vineta) y LibreriaDeTormentas (Bolt)'],
       ['El registro de fallos y avisos', 'RegistroSistema (Fallo, Aviso, TotalFallos)'],
       ['El mundo interior y su voz', 'SubmundoGrimorio (VozInteriorActiva)'],
       ['Las pruebas automáticas', 'tools/arnes_v6224 (los bancos de la casa) y tools/repite_bancos_v6247.sh']],
      anchos=[3600, 5800])

ajustes = doc.settings.element
u = OxmlElement('w:updateFields'); u.set(qn('w:val'), 'true'); ajustes.append(u)
doc.save(SALIDA)
print('guardado', SALIDA)
