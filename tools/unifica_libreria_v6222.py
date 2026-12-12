#!/usr/bin/env python3
# unifica_libreria_v6222.py — v6.222 — LA LIBRERÍA ÚNICA DE ESTELAS Y HACES.
#
#   python3 tools/unifica_libreria_v6222.py [--arnes /ruta/al/arnes]
#
# La letra: «investiga las librerías de estela y haz, o rayo concentrado y
# combinalas […] y convertirla en una unica libreria». Este script hace la
# primera mitad, la mecánica: mueve las bibliotecas de estelas y haces a UNA
# carpeta (Content/VFX/Libreria) y las cuelga de UNA sola puerta de entrada,
# la clase estática parcial `Efectos`:
#
#   EstelaLib          -> Efectos.Estelas          HazLib          -> Efectos.Haces
#   MascarasLib        -> Efectos.Mascaras         HazConcentradoLib -> Efectos.Soles
#   CurvasVFX          -> Efectos.Curvas           HazProyectadoLib -> Efectos.HazProyectado
#   RecetasVFX         -> Efectos.Recetas          RayoLib         -> Efectos.Rayos
#   DefinitivasLib     -> Efectos.Recursos         RayoStrip       -> Efectos.Cintas
#
# Los ALGORITMOS no se tocan (son los que verificaron los bancos de las
# versiones anteriores): solo cambian de casa y de nombre. Los tipos de datos
# con nombre inglés pasan al español (PerfilDeEstela, ParametrosDeRayo,
# RayoGenerado, RangoFlotante, CurvaDeEfecto, RastroDeEstela) y los dos
# ModSystem también (SistemaDeEstelas, SistemaDeRayos).
#
# Idempotente: si ya está hecho, no hace nada.
import os
import re
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
VFX = os.path.join(RAIZ, "AethonMod", "Content", "VFX")
DESTINO = os.path.join(VFX, "Libreria")

# nombre viejo del archivo -> nombre nuevo
ARCHIVOS = {
    "EstelaLib.cs": "Efectos.Estelas.cs",
    "EstelaPintada.cs": "EstelaPintada.cs",
    "EstelasPintadasSystem.cs": "SistemaDeEstelas.cs",
    "MascarasLib.cs": "Efectos.Mascaras.cs",
    "Mascaras.Generado.cs": "Mascaras.Generado.cs",
    "CurvasVFX.cs": "Efectos.Curvas.cs",
    "RecetasVFX.cs": "Efectos.Recetas.cs",
    "HazPorCapas.cs": "HazPorCapas.cs",
    "HazLib.cs": "Efectos.Haces.cs",
    "HazConcentradoLib.cs": "Efectos.Soles.cs",
    "HazProyectadoLib.cs": "Efectos.HazProyectado.cs",
    "RayoLib.cs": "Efectos.Rayos.cs",
    "RayoStrip.cs": "Efectos.Cintas.cs",
    "DefinitivasLib.cs": "Efectos.Recursos.cs",
    "NacimientoDeProyectil.cs": "NacimientoDeProyectil.cs",
}

# clases estáticas que pasan a ser anidadas de Efectos: viejo -> nuevo
ANIDADAS = {
    "EstelaLib": "Estelas",
    "MascarasLib": "Mascaras",
    "CurvasVFX": "Curvas",
    "RecetasVFX": "Recetas",
    "HazLib": "Haces",
    "HazConcentradoLib": "Soles",
    "HazProyectadoLib": "HazProyectado",
    "RayoLib": "Rayos",
    "RayoStrip": "Cintas",
    "DefinitivasLib": "Recursos",
}

# los miembros de la antigua MascarasLib: sirven para distinguir, en un
# archivo a medio convertir, «Mascaras.Ficha» (la biblioteca) de
# «Mascaras.LlamaDeEstela» (el catálogo de texturas, que sigue fuera).
MIEMBROS_DE_MASCARA = {
    "Aplicar", "Brillo", "Canonicalizar", "ClaveDeRampa", "Cuadro",
    "Descargar", "DibujarHoja", "DibujarMascara", "Ficha", "HayGraficos",
    "MuestraRampa", "Raiz", "RealceNucleo", "Textura", "Tratada",
    "UmbralNucleo",
}

# renombres de tipos y sistemas (palabra completa), viejo -> nuevo.
# Las bibliotecas anidadas se escriben SIEMPRE con su puerta:
# RayoStrip.Filamento -> Efectos.Cintas.Filamento (nunca Cintas.Filamento,
# que el compilador no encuentra desde fuera de Efectos).
RENOMBRES = {viejo: "Efectos." + nuevo for viejo, nuevo in ANIDADAS.items()}
RENOMBRES.update({
    "EstelaProfile": "PerfilDeEstela",
    "EstelaTrack": "RastroDeEstela",
    "RayoParams": "ParametrosDeRayo",
    "RayoBolt": "RayoGenerado",
    "RangoF": "RangoFlotante",
    "CurvaVFX": "CurvaDeEfecto",
    "EstelasPintadasSystem": "SistemaDeEstelas",
    "RayoSistema": "SistemaDeRayos",
})


def trocear_tipos(cuerpo):
    """Parte el cuerpo de un namespace en trozos: cada trozo es un tipo de
    primer nivel (con sus comentarios y atributos de cabecera) o el texto que
    queda entre medias. Devuelve [(nombre_o_None, texto)]."""
    trozos = []
    inicio = 0          # dónde empieza el trozo actual
    i = 0
    n = len(cuerpo)
    prof = 0
    estado = "codigo"
    nombre_actual = None
    while i < n:
        c = cuerpo[i]
        d = cuerpo[i + 1] if i + 1 < n else ""
        if estado == "linea":
            if c == "\n":
                estado = "codigo"
        elif estado == "bloque":
            if c == "*" and d == "/":
                estado = "codigo"
                i += 1
        elif estado == "cadena":
            if c == "\\":
                i += 1
            elif c == '"':
                estado = "codigo"
        elif estado == "char":
            if c == "\\":
                i += 1
            elif c == "'":
                estado = "codigo"
        else:
            if c == "/" and d == "/":
                estado = "linea"
                i += 1
            elif c == "/" and d == "*":
                estado = "bloque"
                i += 1
            elif c == '"':
                estado = "cadena"
            elif c == "'":
                estado = "char"
            elif c == "{":
                if prof == 0:
                    # la llave abre un tipo de primer nivel: mira hacia atrás
                    # para ver cuál es (la última declaración antes de la llave)
                    previo = cuerpo[inicio:i]
                    m = None
                    for mm in re.finditer(
                            r"\b(?:class|struct|enum|interface)\s+([A-Za-z_]\w*)", previo):
                        m = mm
                    if m is None or ";" in previo[m.end():]:
                        # no es un tipo (un namespace, un bloque suelto…): se
                        # trata como texto plano hasta cerrar la llave
                        nombre_actual = None
                    else:
                        nombre_actual = m.group(1)
                prof += 1
            elif c == "}":
                prof -= 1
                if prof == 0 and nombre_actual is not None:
                    fin = i + 1
                    # la nueva línea que cierra el tipo viaja con él
                    if fin < n and cuerpo[fin] == "\n":
                        fin += 1
                    trozos.append((nombre_actual, cuerpo[inicio:fin]))
                    inicio = fin
                    nombre_actual = None
        i += 1
    if inicio < n:
        trozos.append((None, cuerpo[inicio:]))
    return trozos


def sangrar(texto, espacios=4):
    relleno = " " * espacios
    lineas = texto.split("\n")
    return "\n".join((relleno + l) if l.strip() else l for l in lineas)


def envolver_archivo(ruta):
    with open(ruta, encoding="utf-8") as f:
        texto = f.read()
    if "partial class Efectos" in texto:
        return False        # ya está hecho
    m_ns = re.search(r"^namespace\s+([\w\.]+)\s*\r?\n\{\r?\n", texto, re.M)
    if not m_ns:
        raise SystemExit(f"[unifica] no encuentro el namespace en {ruta}")
    cabeza = texto[:m_ns.end()]
    resto = texto[m_ns.end():]
    fin = resto.rstrip()
    if not fin.endswith("}"):
        raise SystemExit(f"[unifica] el namespace no cierra en {ruta}")
    cuerpo = resto[:resto.rstrip().rfind("}")]
    cola = resto[resto.rstrip().rfind("}"):]
    sal = []
    for nombre, trozo in trocear_tipos(cuerpo):
        if nombre in ANIDADAS:
            nuevo = ANIDADAS[nombre]
            trozo2, k = re.subn(r"\b(class)\s+%s\b" % re.escape(nombre),
                                r"\1 %s" % nuevo, trozo, count=1)
            if k != 1:
                raise SystemExit(f"[unifica] no renombré {nombre} en {ruta}")
            # la clase anida: se declara parcial para compartir la puerta
            trozo2 = re.sub(r"(\bclass\s+%s\b)" % nuevo, r"partial \1", trozo2, count=1)
            trozo2 = re.sub(r"(public|internal)\s+(static\s+)?(sealed\s+)?partial\s+class",
                            lambda mm: (mm.group(1) + " static partial class")
                            if mm.group(2) else mm.group(0),
                            trozo2, count=1)
            sal.append("    /// <summary>La puerta de entrada de la librería única de\n"
                       "    /// efectos: <c>Efectos.%s</c> es la antigua <c>%s</c>.</summary>\n"
                       "    public static partial class Efectos\n    {\n%s    }\n"
                       % (nuevo, nombre, sangrar(trozo2.rstrip("\n") + "\n")))
        else:
            sal.append(trozo)
    nuevo_texto = cabeza + "".join(sal).rstrip("\n") + "\n" + cola
    # DENTRO de Efectos el nombre «Mascaras» ya es la biblioteca anidada y
    # tapa al catálogo del mismo nombre: el catálogo se escribe con su ruta
    # completa para que apunte siempre a la clase de fuera.
    nuevo_texto = re.sub(
        r"(?<![\w:\.])Mascaras\.(\w+)",
        lambda mm: mm.group(0) if mm.group(1) in MIEMBROS_DE_MASCARA
        else "global::AethonMod.Content.VFX.Mascaras." + mm.group(1),
        nuevo_texto)
    with open(ruta, "w", encoding="utf-8") as f:
        f.write(nuevo_texto)
    return True


def desacer_acortes(ruta):
    """Repara un archivo a medio convertir por la primera versión de este
    script, que dejaba los nombres cortos («Cintas.Filamento»,
    «Mascaras.Ficha», «Curvas.Evaluar») sin la puerta Efectos. Devuelve los
    nombres a los viejos para que el renombrado de abajo los convierta bien.
    «Mascaras.Algo» solo se toca si «Algo» es un miembro de la biblioteca:
    «Mascaras.LlamaDeEstela» es el catálogo y se queda como está."""
    with open(ruta, encoding="utf-8") as f:
        texto = f.read()
    nuevo = texto
    for viejo, corto in ANIDADAS.items():
        if corto == "Mascaras":
            nuevo = re.sub(r"(?<![\w\.])Mascaras\.(\w+)",
                           lambda mm: ("MascarasLib." + mm.group(1))
                           if mm.group(1) in MIEMBROS_DE_MASCARA else mm.group(0),
                           nuevo)
        else:
            nuevo = re.sub(r"(?<![\w\.])%s\b" % re.escape(corto), viejo, nuevo)
    if nuevo != texto:
        with open(ruta, "w", encoding="utf-8") as f:
            f.write(nuevo)


def renombrar_en(ruta, reparar=False):
    # El deshacer de acortes SOLO se aplica donde hace falta (el arnés que
    # convirtió la primera versión del script): en el mod los nombres cortos
    # son también identificadores legítimos («Rayos = 0» en AuraPerfil).
    if reparar:
        desacer_acortes(ruta)
    with open(ruta, encoding="utf-8") as f:
        texto = f.read()
    nuevo = texto
    # primero los nombres largos (RayoLib antes que nada que lo contenga):
    # \b garantiza palabra completa y que «RayoLibrería» no se rompa.
    for viejo in sorted(RENOMBRES, key=len, reverse=True):
        nuevo = re.sub(r"\b%s\b" % re.escape(viejo), RENOMBRES[viejo], nuevo)
    if nuevo != texto:
        with open(ruta, "w", encoding="utf-8") as f:
            f.write(nuevo)
        return 1
    return 0


def arreglar_declaraciones():
    """Repara una declaracion anidada escrita con la puerta («class
    Efectos.Cintas»): dentro de Efectos la declaracion es solo el nombre
    corto («class Cintas»)."""
    for ruta in fuentes(DESTINO):
        with open(ruta, encoding="utf-8") as f:
            t = f.read()
        t2 = re.sub(r"\bclass\s+Efectos\.(\w+)", r"class \1", t)
        if t2 != t:
            with open(ruta, "w", encoding="utf-8") as f:
                f.write(t2)


def arreglar_resumenes():
    """Deja en una línea legible la cabecera de cada biblioteca anidada
    (el repaso de nombres toca también los comentarios: aquí se reescribe)."""
    for ruta in fuentes(DESTINO):
        with open(ruta, encoding="utf-8") as f:
            t = f.read()

        def cambia(m):
            anidada = m.group(1)
            vieja = [v for v, n in ANIDADAS.items() if n == anidada]
            return ("    /// <summary>%s — la antigua %s, dentro de la librería "
                    "única.</summary>\n" % ("Efectos." + anidada,
                                            vieja[0] if vieja else anidada))
        t2 = re.sub(r"    /// <summary>La puerta de entrada de la librería única de\n"
                    r"    /// efectos: <c>Efectos\.(\w+)</c> es la antigua <c>[\w\.]+</c>\.</summary>\n",
                    cambia, t)
        if t2 != t:
            with open(ruta, "w", encoding="utf-8") as f:
                f.write(t2)


def fuentes(carpeta):
    for d, _, fs in os.walk(carpeta):
        for f in fs:
            if f.endswith(".cs"):
                yield os.path.join(d, f)


def main():
    arnes = None
    if "--arnes" in sys.argv:
        arnes = sys.argv[sys.argv.index("--arnes") + 1]
    os.makedirs(DESTINO, exist_ok=True)
    movidos = envueltos = 0
    for viejo, nuevo in ARCHIVOS.items():
        src = os.path.join(VFX, viejo)
        dst = os.path.join(DESTINO, nuevo)
        if os.path.exists(src) and not os.path.exists(dst):
            os.rename(src, dst)
            movidos += 1
        if os.path.exists(dst):
            if envolver_archivo(dst):
                envueltos += 1
    cambiados = 0
    for ruta in fuentes(os.path.join(RAIZ, "AethonMod")):
        cambiados += renombrar_en(ruta)
    a_cambiados = 0
    if arnes and os.path.isdir(arnes):
        for ruta in fuentes(arnes):
            a_cambiados += renombrar_en(ruta, reparar=True)
    arreglar_declaraciones()
    arreglar_resumenes()
    print(f"[unifica] movidos {movidos} · envueltos {envueltos} · "
          f"archivos del mod renombrados {cambiados} · del arnés {a_cambiados}")


if __name__ == "__main__":
    main()
