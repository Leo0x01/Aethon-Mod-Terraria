#!/usr/bin/env python3
"""gen_textos_v6222.py — LOS TEXTOS DE LAS 26 ARMAS DE LA LIBRERÍA COMBINADA.

La letra de la v6.222: «a partir de ahora todo el texto en español estará en
es-ES_Mods.AethonMod.hjson». Este generador escribe las claves de las armas
nuevas (DisplayName y Tooltip de cada ítem, DisplayName de cada proyectil) en
los dos archivos de texto del mod:

  · en-US_Mods.AethonMod.hjson  — los textos en inglés (el idioma por defecto)
  · es-ES_Mods.AethonMod.hjson  — los textos en español

Es idempotente: borra el bloque que generó antes (marcado con INICIO/FIN) y
lo vuelve a escribir. Uso:  python3 tools/gen_textos_v6222.py
"""
import pathlib
import re
import sys

RAIZ = pathlib.Path(__file__).resolve().parent.parent / "AethonMod" / "Localization"

# (clase del ítem, nombre en inglés, nombre en español, líneas en inglés, líneas en español)
ARMAS = [
    (
        "IraDeUnSerExterior", "Ira de un Ser Exterior", "Ira de un Ser Exterior",
        ["The reference beam of the Aethon Sealed boss and of the Eternal's grimoire",
         "Charges, then burns for ten seconds following your cursor",
         "The very beam the boss fires: use it to learn its rhythm"],
        ["El haz de referencia del jefe Aethon Sellado y del grimorio del Eterno",
         "Carga y luego arde diez segundos siguiendo tu cursor",
         "El mismo haz que dispara el jefe: úsalo para aprender su ritmo"],
    ),
    (
        "IraDeUnSerExteriorAlba", "Ira de un Ser Exterior: Alba", "Ira de un Ser Exterior: Alba",
        ["The Ira of the dawn: gold and white, with suns running along the beam",
         "Charges sooner and hits faster than the reference beam"],
        ["La Ira del alba: oro y blanco, con soles corriendo por el haz",
         "Carga antes y golpea más rápido que el haz de referencia"],
    ),
    (
        "IraDeUnSerExteriorEclipse", "Ira de un Ser Exterior: Eclipse", "Ira de un Ser Exterior: Eclipse",
        ["The Ira of the eclipse: dark purple, wrapped in lightning",
         "Longer charge, slower and heavier hits",
         "Every enemy it burns is left in ink smoke"],
        ["La Ira del eclipse: morado oscuro, envuelta en relámpagos",
         "Carga más tarde y golpea más despacio, pero más fuerte",
         "A cada enemigo que quema lo deja entre humo de tinta"],
    ),
    (
        "IraDeUnSerExteriorMarea", "Ira de un Ser Exterior: Marea", "Ira de un Ser Exterior: Marea",
        ["The Ira of the tide: blue and turquoise, with wave rings",
         "A wider beam that hits faster and deals less damage"],
        ["La Ira de la marea: azul y turquesa, con anillos de onda",
         "Un haz más ancho que golpea más rápido y hace menos daño"],
    ),
    (
        "AgujaDelCometa", "Needle of the Comet", "Aguja del Cometa",
        ["Fires nine golden needles in bursts",
         "Each needle keeps the bearing it was born with",
         "Fires again as soon as the last needle dies"],
        ["Dispara nueve agujas de oro a ráfagas",
         "Cada aguja conserva el rumbo con el que nació",
         "Vuelve a disparar en cuanto muere la última aguja"],
    ),
    (
        "PrismaDeLosSieteAngulos", "Prism of the Seven Angles", "Prisma de los Siete Ángulos",
        ["The beam orbits around you, turning through seven colors",
         "Its mouth spins around your head: stay close to your enemies"],
        ["El haz gira a tu alrededor pasando por siete colores",
         "Su boca da vueltas sobre tu cabeza: quédate cerca de tus enemigos"],
    ),
    (
        "SerpienteDeTinta", "Serpent of Ink", "Serpiente de Tinta",
        ["A channel that slithers like a serpent and seeks the nearest enemy",
         "Its body follows the path that its head draws"],
        ["Un conducto que serpea como una serpiente y busca al enemigo más cercano",
         "Su cuerpo sigue el camino que dibuja su cabeza"],
    ),
    (
        "LatigoDeCometa", "Whip of the Comet", "Látigo de Cometa",
        ["Four wide whip cracks that sweep alternately to each side",
         "Each crack is faster and shriller than the last"],
        ["Cuatro latigazos anchos que barren alternando hacia cada lado",
         "Cada latigazo es más rápido y más agudo que el anterior"],
    ),
    (
        "OjosDelEspejo", "Eyes of the Mirror", "Ojos del Espejo",
        ["Summons two floating eyes at your sides",
         "Both fire at your cursor at the same time"],
        ["Invoca dos ojos flotantes a tus lados",
         "Los dos disparan a tu cursor al mismo tiempo"],
    ),
    (
        "ColumnaDelCielo", "Pillar of the Sky", "Columna del Cielo",
        ["Calls three pillars of light that fall from the sky",
         "Each pillar dies where it touches a block, with thunder and an impact"],
        ["Llama tres columnas de luz que caen del cielo",
         "Cada columna muere donde toca un bloque, con trueno y golpe en el suelo"],
    ),
    (
        "VeredictoDelAlba", "Verdict of Dawn", "Veredicto del Alba",
        ["A golden lens comes down from above, scanning the ground",
         "Freezes the instant of every fourth hit",
         "'In the dawn, nothing hides'"],
        ["Una lente dorada baja desde arriba escaneando el suelo",
         "Congela el instante de cada cuarto golpe",
         "«En el alba nada se esconde»"],
    ),
    (
        "HiloQueCose", "Thread that Sews", "Hilo que Cose",
        ["The channel passes through up to five enemies, sewing them together",
         "It mends its path while it burns"],
        ["El conducto pasa por hasta cinco enemigos, cosiéndolos",
         "Remienda su camino mientras arde"],
    ),
    (
        "TruenoDelEco", "Thunder of the Echo", "Trueno del Eco",
        ["Six echoes, each longer and stronger than the last",
         "Ends with a final thunder that shakes the screen"],
        ["Seis ecos, cada uno más largo y más fuerte que el anterior",
         "Termina con un trueno final que sacude la pantalla"],
    ),
    (
        "PenduloEmpapado", "Drenched Pendulum", "Péndulo Empapado",
        ["The beam swings like a pendulum",
         "Every enemy it hits pushes the swing harder"],
        ["El haz se balancea como un péndulo",
         "Cada enemigo que golpea empuja el balanceo con más fuerza"],
    ),
    (
        "BrujulaQueFija", "Compass that Fixes", "Brújula que Fija",
        ["Spins while it charges",
         "Locks onto the nearest enemy and digs into it until it burns out"],
        ["Gira mientras carga",
         "Se clava en el enemigo más cercano y no lo suelta hasta apagarse"],
    ),
    (
        "RelojDeLasDosLunas", "Clock of the Two Moons", "Reloj de las Dos Lunas",
        ["Six moons that alternate violet and gold",
         "Each moon burns with its own color and its own rhythm"],
        ["Seis lunas que alternan violeta y oro",
         "Cada luna arde con su propio color y su propio ritmo"],
    ),
    (
        "ChispaRunica", "Runic Spark", "Chispa Rúnica",
        ["A golden glyph that enters orbit around its prey",
         "It strikes every time it circles it, then leaves along the tangent",
         "Crosses walls"],
        ["Un glifo dorado que entra en órbita alrededor de su presa",
         "Golpea cada vez que la rodea y luego sale por la tangente",
         "Atraviesa los muros"],
    ),
    (
        "FuegoFatuo", "Will-o'-the-Wisp", "Fuego Fatuo",
        ["A slow wisp that meanders through walls",
         "Burns nearby enemies with the only burn of the mod: the void of the outer one",
         "It does not chase and does not explode: it invites them to come close"],
        ["Una llama lenta que pasea dibujando meandros y atraviesa los muros",
         "Quema con la única quemadura del mod: la del vacío exterior",
         "No persigue ni estalla: invita al enemigo a acercarse"],
    ),
    (
        "AbanicoDePlumas", "Fan of Feathers", "Abanico de Plumas",
        ["Unfolds three feathers",
         "They brake, wait in the air choosing a prey and dive on it"],
        ["Despliega tres plumas",
         "Frenan, esperan en el aire eligiendo presa y se lanzan sobre ella"],
    ),
    (
        "JabalinaDeEscarcha", "Javelin of Frost", "Jabalina de Escarcha",
        ["The fastest projectile of the library",
         "Leaves ice shards, chills its prey with Frostburn and freezes the instant of the hit"],
        ["El proyectil más rápido de la librería",
         "Deja esquirlas de hielo, hiela a su presa y congela el instante del golpe"],
    ),
    (
        "RelampagoEncadenado", "Chained Lightning", "Relámpago Encadenado",
        ["A golden bolt that runs in a zigzag",
         "Every body it pierces, it teleports to the next one it has not visited, up to five",
         "Crosses walls"],
        ["Un rayo dorado que corre en zigzag",
         "Cada cuerpo que atraviesa lo teletransporta al siguiente que no ha visitado, hasta cinco",
         "Atraviesa los muros"],
    ),
    (
        "CometaDeTinta", "Comet of Ink", "Cometa de Tinta",
        ["An ink comet that arcs and passes through enemies",
         "Where it lands it splashes: full damage at the center, half at the edge",
         "Leaves the void burn on those it soaks"],
        ["Un cometa de tinta que sale en arco y atraviesa a los enemigos",
         "Donde cae salpica: daño entero en el centro y la mitad en el borde",
         "Deja la quemadura del vacío a los que empapa"],
    ),
    (
        "AnillosDelVacio", "Rings of the Void", "Anillos del Vacío",
        ["A hollow ring that grows from the width of a hand to one hundred and fifty pixels",
         "It only hits the enemies that are on its edge",
         "Crosses walls"],
        ["Un anillo hueco que crece desde el ancho de una mano hasta ciento cincuenta píxeles",
         "Solo golpea a los enemigos que están sobre su borde",
         "Atraviesa los muros"],
    ),
    (
        "VelaDelAlba", "Candle of Dawn", "Vela del Alba",
        ["Flies to where you aim and plants itself there",
         "For six seconds a thin plasma beam spins around it",
         "Its beam burns with the void of the outer one"],
        ["Vuela hasta donde apuntas y se planta allí",
         "Durante seis segundos gira a su alrededor un haz fino de plasma",
         "Su haz quema con la quemadura del vacío exterior"],
    ),
    (
        "CuernoDeLaMarea", "Horn of the Tide", "Cuerno de la Marea",
        ["A wave that runs along the ground, hops and bounces off walls",
         "It grows as it lives and pushes enemies with great force"],
        ["Una ola que corre por el suelo, salta y rebota en las paredes",
         "Crece mientras vive y empuja a los enemigos con mucha fuerza"],
    ),
    (
        "ArpaDeEstrellas", "Harp of Stars", "Arpa de Estrellas",
        ["Each shot is a note: seven notes, seven colors and seven wave shapes",
         "Every seventh use plays a chord of seven stars"],
        ["Cada disparo es una nota: siete notas, siete colores y siete ondas distintas",
         "Cada séptimo uso toca un acorde de siete estrellas"],
    ),
]

# (clase del proyectil, nombre en inglés, nombre en español)
PROYECTILES = [
    ("IraDeUnSerExteriorProyectil", "Ira de un Ser Exterior", "Ira de un Ser Exterior"),
    ("IraDeUnSerExteriorAlbaProyectil", "Ira of the Dawn", "Ira del Alba"),
    ("IraDeUnSerExteriorEclipseProyectil", "Ira of the Eclipse", "Ira del Eclipse"),
    ("IraDeUnSerExteriorMareaProyectil", "Ira of the Tide", "Ira de la Marea"),
    ("AgujaDelCometaProyectil", "Needle of the Comet", "Aguja del Cometa"),
    ("PrismaDeLosSieteAngulosProyectil", "Prism of the Seven Angles", "Prisma de los Siete Ángulos"),
    ("SerpienteDeTintaProyectil", "Serpent of Ink", "Serpiente de Tinta"),
    ("LatigoDeCometaProyectil", "Whip of the Comet", "Látigo de Cometa"),
    ("OjosDelEspejoProyectil", "Eye of the Mirror", "Ojo del Espejo"),
    ("ColumnaDelCieloProyectil", "Pillar of the Sky", "Columna del Cielo"),
    ("VeredictoDelAlbaProyectil", "Verdict of Dawn", "Veredicto del Alba"),
    ("HiloQueCoseProyectil", "Thread that Sews", "Hilo que Cose"),
    ("TruenoDelEcoProyectil", "Thunder of the Echo", "Trueno del Eco"),
    ("PenduloEmpapadoProyectil", "Drenched Pendulum", "Péndulo Empapado"),
    ("BrujulaQueFijaProyectil", "Compass that Fixes", "Brújula que Fija"),
    ("RelojDeLasDosLunasProyectil", "Clock of the Two Moons", "Reloj de las Dos Lunas"),
    ("ChispaRunicaProyectil", "Runic Spark", "Chispa Rúnica"),
    ("FuegoFatuoProyectil", "Will-o'-the-Wisp", "Fuego Fatuo"),
    ("AbanicoDePlumasProyectil", "Feather of the Fan", "Pluma del Abanico"),
    ("JabalinaDeEscarchaProyectil", "Javelin of Frost", "Jabalina de Escarcha"),
    ("RelampagoEncadenadoProyectil", "Chained Lightning", "Relámpago Encadenado"),
    ("CometaDeTintaProyectil", "Comet of Ink", "Cometa de Tinta"),
    ("AnillosDelVacioProyectil", "Ring of the Void", "Anillo del Vacío"),
    ("VelaDelAlbaProyectil", "Candle of Dawn", "Vela del Alba"),
    ("CuernoDeLaMareaProyectil", "Horn of the Tide", "Cuerno de la Marea"),
    ("ArpaDeEstrellasProyectil", "Star of the Harp", "Estrella del Arpa"),
]

BOLSA = {
    "en": (
        "DisplayName: \"Bag of the Effect Weapons\"",
        "Tooltip: \"The weapons of the combined effects library.\\n"
        "The seven of v6.221 and the twenty-six of v6.222: the reference Ira de un Ser Exterior,\\n"
        "its three versions (Alba, Eclipse and Marea), twelve beams of its own and ten trail weapons\\n"
        "Right click to receive the ones you are missing\"",
        "Entregado: The Bag of the Effect Weapons arrives in your inventory.",
    ),
    "es": (
        "DisplayName: \"Bolsa de las Armas de Efectos\"",
        "Tooltip: \"Las armas de la librería combinada de efectos.\\n"
        "Las siete de la v6.221 y las veintiséis de la v6.222: la Ira de un Ser Exterior de referencia,\\n"
        "sus tres versiones (Alba, Eclipse y Marea), doce haces propios y diez armas de estela\\n"
        "Clic derecho: te entrega las que te falten\"",
        "Entregado: La Bolsa de las Armas de Efectos llega a tu inventario con 26 armas nuevas.",
    ),
}


def entre_comillas(texto):
    # Las líneas de ayuda viajan como saltos de línea escapados (\n) dentro de
    # una cadena entre comillas: la forma más robusta de escribir en hjson.
    texto = texto.replace("\\", "\\\\").replace('"', '\\"').replace("\n", "\\n")
    return '"' + texto + '"'


def bloque_items(indice):
    # Los marcadores van sangrados con un tabulador, como el resto del archivo.
    lineas = ["\t" + INI_ITEMS.format(indice)]
    for clase, en, es, en_lineas, es_lineas in ARMAS:
        nombre, ayuda = (en, en_lineas) if indice == "en" else (es, es_lineas)
        lineas.append("\t{0}: {{\n\t\tDisplayName: {1}\n\t\tTooltip: {2}\n\t}}".format(
            clase, entre_comillas(nombre), entre_comillas("\n".join(ayuda))))
    lineas.append("\t" + FIN_ITEMS.format(indice))
    return "\n".join(lineas) + "\n"


def bloque_proyectiles(indice):
    lineas = ["\t" + INI_PROYECTILES]
    for clase, en, es in PROYECTILES:
        nombre = en if indice == "en" else es
        lineas.append("\t{0}.DisplayName: {1}".format(clase, entre_comillas(nombre)))
    lineas.append("\t" + FIN_PROYECTILES)
    return "\n".join(lineas) + "\n"


def bloque_bolsa(indice):
    nombre, ayuda, entregado = BOLSA[indice]
    return ("\tBolsaDeLasArmasDeEfectos: {{\n\t\t{0}\n\t\t{1}\n\t\t{2}\n\t}}"
            .format(nombre, ayuda, entregado))


INI_ITEMS = "// v6.222 — INICIO DE LAS ARMAS DE LA LIBRERÍA COMBINADA ({0}) — bloque generado por tools/gen_textos_v6222.py"
FIN_ITEMS = "// v6.222 — FIN DE LAS ARMAS DE LA LIBRERÍA COMBINADA ({0})"
INI_PROYECTILES = "// v6.222 — INICIO DE LOS PROYECTILES DE LAS ARMAS DE LA LIBRERÍA COMBINADA — bloque generado por tools/gen_textos_v6222.py"
FIN_PROYECTILES = "// v6.222 — FIN DE LOS PROYECTILES DE LAS ARMAS DE LA LIBRERÍA COMBINADA"


def reemplazar_bloque(texto, inicio, fin, nuevo, ancla):
    """Quita el bloque marcado (si existe) y lo escribe justo después de «ancla»."""
    a = texto.find(inicio)
    if a != -1:
        b = texto.find(fin, a)
        if b == -1:
            sys.exit("[textos] El marcador de fin no existe: " + fin)
        hasta = texto.index("\n", b) + 1
        # la línea en blanco de separación que dejó el bloque anterior
        if texto[hasta:hasta + 1] == "\n":
            hasta += 1
        texto = texto[:a] + texto[hasta:]
    posicion = texto.index(ancla) + len(ancla)
    return texto[:posicion] + nuevo + texto[posicion:]


def reemplazar_bolsa(texto, nuevo):
    patron = re.compile(r"^\tBolsaDeLasArmasDeEfectos: \{\n.*?\n\t\}\n", re.M | re.S)
    if len(patron.findall(texto)) != 1:
        sys.exit("[textos] No encontré exactamente un bloque de la bolsa")
    return patron.sub(lambda _: nuevo + "\n", texto, count=1)


def main():
    for indice, archivo in (("en", "en-US_Mods.AethonMod.hjson"), ("es", "es-ES_Mods.AethonMod.hjson")):
        ruta = RAIZ / archivo
        texto = ruta.read_text(encoding="utf-8")
        texto = reemplazar_bloque(texto, INI_ITEMS.format(indice), FIN_ITEMS.format(indice),
                                  bloque_items(indice), "Items: {\n")
        texto = reemplazar_bloque(texto, INI_PROYECTILES, FIN_PROYECTILES,
                                  bloque_proyectiles(indice), "Projectiles: {\n")
        texto = reemplazar_bolsa(texto, bloque_bolsa(indice))
        ruta.write_text(texto, encoding="utf-8")
        print("[textos] {0}: {1} armas, {2} proyectiles y la bolsa".format(
            archivo, len(ARMAS), len(PROYECTILES)))


if __name__ == "__main__":
    main()
