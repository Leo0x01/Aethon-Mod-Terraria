#!/usr/bin/env python3
# barre_patrones_v6218.py — v6.218 — EL BARRIDO DE PATRONES DE ERROR.
#
# Recorre todos los .cs del mod y reúne CANDIDATOS a error para revisarlos a
# mano (un candidato no es un error hasta leerlo). Cada barrida dice en su
# encabezado qué busca y por qué. Los comentarios se quitan antes de buscar,
# para no contar como código lo que solo es una nota.
#   python3 scripts/barre_patrones_v6218.py            → logs/auditoria_patrones_v6218.txt
# Hechos de tModLoader en los que se apoya (leídos en su IL, scripts/hechos_tml_v6218.py):
#   · TagCompound.Get<T>("clave") lanza System.IO.IOException si la clave no está.
#   · Projectile.ai y localAI miden Projectile.maxAI = 4 huecos.
#   · Main.player mide 255: un target 255 está fuera del arreglo.
import json
import pathlib
import re

import hjson

RAIZ = pathlib.Path('/home/z/my-project/mod/Aethon-Mod-Terraria/AethonMod')
SALIDA_TXT = pathlib.Path('/home/z/my-project/logs/auditoria_patrones_v6218.txt')
SALIDA_JSON = pathlib.Path('/home/z/my-project/logs/auditoria_patrones_v6218.json')


def limpiar(texto):
    """las líneas sin comentarios (las cadenas se conservan tal cual)"""
    salida = []
    estado = 'codigo'
    for linea in texto.splitlines():
        i, n, nueva = 0, len(linea), []
        while i < n:
            c = linea[i]
            d = linea[i + 1] if i + 1 < n else ''
            if estado == 'codigo':
                if linea[i:i + 3] == '"""':
                    estado = 'cruda'
                    i += 3
                    continue
                if c == '/' and d == '/':
                    break
                if c == '/' and d == '*':
                    estado = 'bloque'
                    i += 2
                    continue
                if c == '"':
                    estado = 'literal' if (i > 0 and linea[i - 1] == '@') else 'cadena'
                elif c == "'":
                    j = linea.find("'", i + 1)
                    j = len(linea) if j < 0 else j + 1
                    nueva.append(linea[i:j])
                    i = j
                    continue
                nueva.append(c)
                i += 1
            elif estado == 'cadena':
                nueva.append(c)
                if c == '\\' and i + 1 < n:
                    nueva.append(d)
                    i += 2
                    continue
                if c == '"':
                    estado = 'codigo'
                i += 1
            elif estado == 'literal':
                nueva.append(c)
                if c == '"':
                    if d == '"':
                        nueva.append(d)
                        i += 2
                        continue
                    estado = 'codigo'
                i += 1
            elif estado == 'bloque':
                if c == '*' and d == '/':
                    estado = 'codigo'
                    i += 2
                    continue
                i += 1
            else:  # cadena cruda: termina en la siguiente línea con """
                if linea[i:i + 3] == '"""':
                    estado = 'codigo'
                    i += 3
                    nueva.append('"""')
                    continue
                i += 1
        salida.append(''.join(nueva))
    return salida


def fuera_de_cadenas(texto):
    """el texto con el contenido de las cadenas en blanco (para contar paréntesis)"""
    return re.sub(r'"(?:[^"\\]|\\.)*"', lambda m: '"' + ' ' * (len(m.group(0)) - 2) + '"', texto)


ARCHIVOS = sorted(p for p in RAIZ.rglob('*.cs') if '/obj/' not in str(p) and '/bin/' not in str(p))
BRUTO = {p: p.read_text(encoding='utf-8', errors='replace') for p in ARCHIVOS}
LIMPIO = {p: limpiar(t) for p, t in BRUTO.items()}


def rel(ruta):
    return str(ruta.relative_to(RAIZ))


trozos = []


def informe(codigo, titulo, hallazgos, maximo=60):
    trozos.append('')
    trozos.append('══ %s · %s · %d candidatos' % (codigo, titulo, len(hallazgos)))
    for h in hallazgos[:maximo]:
        if 'linea' in h:
            linea = LIMPIO[h['_ruta']][h['linea']].strip()
            trozos.append('  %s:%d · %s' % (rel(h['_ruta']), h['linea'] + 1, h.get('detalle', '')))
            trozos.append('      ' + linea[:170])
        else:
            trozos.append('  %s · %s' % (h.get('donde', rel(h['_ruta'])), h.get('detalle', '')))
    if len(hallazgos) > maximo:
        trozos.append('  … y %d más' % (len(hallazgos) - maximo))
    return [{'archivo': rel(h['_ruta']), 'linea': h.get('linea', -1) + 1 if 'linea' in h else None,
             'donde': h.get('donde'), 'detalle': h.get('detalle', '')} for h in hallazgos]


RESULTADO = {}


def c01_proyectil_recien_nacido():
    """un proyectil que acaba de nacer puede ya estar muerto: hay que mirar .active"""
    out = []
    for ruta, lineas in LIMPIO.items():
        for i, l in enumerate(lineas):
            m = re.search(r'\b(\w+)\s*=\s*Projectile\.NewProjectile\s*\(', l)
            m2 = re.search(r'\bProjectile\s+(\w+)\s*=\s*Projectile\.NewProjectileDirect\s*\(', l)
            v = (m or m2).group(1) if (m or m2) else None
            if not v:
                continue
            ventana = lineas[i:i + 24]
            usos = [j for j, x in enumerate(ventana)
                    if re.search(r'(Main\.projectile\[%s\]|\b%s\s*\.(?!active|whoAmI))' % (re.escape(v), re.escape(v)), x)]
            usos = [j for j in usos if j > 0 or (m2 and l.find(v + '.', m2.end()) >= 0)]
            if not usos:
                continue
            texto = '\n'.join(ventana[:usos[0] + 4])
            if not re.search(r'%s\s*\.active|projectile\[%s\]\.active' % (re.escape(v), re.escape(v)), texto):
                out.append({'_ruta': ruta, 'linea': i, 'detalle': '«%s» se usa tras nacer sin mirar .active' % v})
    RESULTADO['C01'] = informe('C01', 'proyectil recién nacido usado sin comprobar .active', out)


def c02_target_del_jugador():
    """Main.player[npc.target]: un target 255 (nadie conectado) está fuera del arreglo"""
    out = []
    for ruta, lineas in LIMPIO.items():
        for i, l in enumerate(lineas):
            m = re.search(r'Main\.player\[\s*([\w\.]*?)target\s*\]', l)
            if not m:
                continue
            ventana = '\n'.join(lineas[max(0, i - 8):i + 2])
            if not re.search(r'target\s*(?:!=|<|>=|>|==)\s*\d+|\.active\b|HasValidTarget|validTarget|WhoAmIToPlayerIndex', ventana):
                out.append({'_ruta': ruta, 'linea': i, 'detalle': 'usa Main.player[%starget] sin ver que el target sea válido cerca' % m.group(1)})
    RESULTADO['C02'] = informe('C02', 'Main.player[target] sin comprobar que hay objetivo', out)


def c03_busquedas_sin_nulo():
    """Find/IndexOf devuelven nulo o -1 cuando no hay nada"""
    out = []
    for ruta, lineas in LIMPIO.items():
        for i, l in enumerate(lineas):
            m = re.search(r'\b(\w+)\s*=\s*[\w\.]*\.?(?:Find|FindLast|FindIndex|FindLastIndex|IndexOf|FirstOrDefault|LastOrDefault|SingleOrDefault)\s*\(', l)
            if not m:
                continue
            v = m.group(1)
            ventana = lineas[i + 1:i + 9]
            texto = '\n'.join(ventana)
            if not re.search(r'(\[\s*%s\s*\]|\b%s\s*\.[A-Za-z])' % (re.escape(v), re.escape(v)), texto):
                continue
            previo = '\n'.join(ventana[:next(j for j, x in enumerate(ventana) if re.search(r'(\[\s*%s\s*\]|\b%s\s*\.[A-Za-z])' % (re.escape(v), re.escape(v)), x))])
            if not re.search(r'%s\s*(?:!=\s*null|>=\s*0|<\s*0|==\s*-1|is\s+null|==\s*null)|\?\.' % re.escape(v), previo):
                out.append({'_ruta': ruta, 'linea': i, 'detalle': '«%s» viene de una búsqueda y se usa sin ver si está vacío' % v})
    RESULTADO['C03'] = informe('C03', 'resultado de búsqueda (Find/IndexOf/First) usado sin comprobar', out)


def c04_catch_vacio():
    """un catch vacío se traga el error sin dejar rastro"""
    out = []
    for ruta, lineas in LIMPIO.items():
        for i, l in enumerate(lineas):
            if re.search(r'catch\s*(\([^)]*\))?\s*\{\s*\}\s*$', l):
                out.append({'_ruta': ruta, 'linea': i, 'detalle': 'catch vacío en una línea'})
            elif re.search(r'catch\s*(\([^)]*\))?\s*\{\s*$', l) and i + 1 < len(lineas) and lineas[i + 1].strip() == '}':
                out.append({'_ruta': ruta, 'linea': i, 'detalle': 'catch vacío en dos líneas'})
    RESULTADO['C04'] = informe('C04', 'catch vacío', out)


def c05_estaticos_mutables():
    """un campo estático mutable se comparte entre todas las entidades de su tipo"""
    out = []
    for ruta, lineas in LIMPIO.items():
        for i, l in enumerate(lineas):
            m = re.match(r'\s*(?:\[[^\]]*\]\s*)*(?:public|private|internal|protected)\s+(?:(?:new|unsafe|volatile)\s+)?static\s+(?!const\b|readonly\b)([\w<>\[\],\.\? ]+?)\s+(\w+)\s*(?:=[^=]|;)', l)
            if m:
                out.append({'_ruta': ruta, 'linea': i, 'detalle': 'static %s %s' % (m.group(1).strip(), m.group(2))})
    RESULTADO['C05'] = informe('C05', 'campos estáticos mutables', out)


def cuerpo_del_metodo(lineas, i):
    """las líneas desde la firma hasta la llave que cierra el método (llaves fuera de cadenas)"""
    inicio, fin = i, None
    dentro = 0
    abierto = False
    for j in range(i, min(len(lineas), i + 4000)):
        texto = fuera_de_cadenas(lineas[j])
        for c in texto:
            if c == '{':
                dentro += 1
                abierto = True
            elif c == '}':
                dentro -= 1
        if abierto and dentro <= 0:
            fin = j
            break
    return lineas[inicio:(fin + 1 if fin is not None else len(lineas))]


def c06_datos_guardados():
    """TagCompound.Get lanza IOException si la clave falta: toda clave leída sin guardia debe guardarse siempre"""
    leidos = []
    for ruta, lineas in LIMPIO.items():
        for i, l in enumerate(lineas):
            m = re.search(r'\b(LoadData|LoadWorldData)\s*\(\s*(?:[\w<>]+\s+\w+\s*,\s*)?TagCompound\s+(\w+)\s*\)', l)
            if not m:
                continue
            t = m.group(2)
            cuerpo = cuerpo_del_metodo(lineas, i)
            texto = '\n'.join(cuerpo)
            guardias = [(mm.start(), mm.group(1)) for mm in re.finditer(r'%s\.(?:ContainsKey|TryGet(?:<[^>]+>)?)\(\s*"([^"]+)"' % re.escape(t), texto)]
            for mm in re.finditer(r'%s\.(?:Get(?:String|Int|Float|Double|Bool|Long|Byte|Short|Uint|Ulong)?|Get<[^>]+>)\(\s*"([^"]+)"' % re.escape(t), texto):
                clave = mm.group(1)
                if not any(pos < mm.start() and k == clave for pos, k in guardias):
                    leidos.append((ruta, clave, m.group(1), i))
            for mm in re.finditer(r'%s\[\s*"([^"]+)"\s*\](?!\s*=)' % re.escape(t), texto):
                clave = mm.group(1)
                if not any(pos < mm.start() and k == clave for pos, k in guardias):
                    leidos.append((ruta, clave, m.group(1) + '[]', i))
    out = []
    por_archivo = {}
    for ruta, clave, metodo, linea in leidos:
        por_archivo.setdefault(ruta, []).append((clave, metodo, linea))
    for ruta, lista in por_archivo.items():
        lineas = LIMPIO[ruta]
        siempre, condicional = set(), set()
        for i, l in enumerate(lineas):
            m = re.search(r'\b(SaveData|SaveWorldData)\s*\(\s*(?:[\w<>]+\s+\w+\s*,\s*)?TagCompound\s+(\w+)\s*\)', l)
            if not m:
                continue
            cuerpo = cuerpo_del_metodo(lineas, i)
            base = min([len(x) - len(x.lstrip()) for x in cuerpo[1:] if x.strip()] or [0])
            for x in cuerpo[1:]:
                for mm in re.finditer(r'%s\[\s*"([^"]+)"\s*\]\s*=|%s\.Add\(\s*"([^"]+)"' % (re.escape(m.group(2)), re.escape(m.group(2))), x):
                    clave = mm.group(1) or mm.group(2)
                    (condicional if len(x) - len(x.lstrip()) > base else siempre).add(clave)
        for clave, metodo, linea in sorted(set(lista)):
            if clave in siempre:
                continue
            if clave in condicional:
                out.append({'_ruta': ruta, 'linea': linea, 'detalle': '«%s» se lee en %s sin guardia y SOLO se guarda a veces (una partida sin esa clave no carga)' % (clave, metodo)})
            else:
                out.append({'_ruta': ruta, 'linea': linea, 'detalle': '«%s» se lee en %s sin guardia y no se guarda nunca en el mismo archivo' % (clave, metodo)})
    RESULTADO['C06'] = informe('C06', 'datos guardados: clave leída sin guardia que falta en alguna partida', out)
    RESULTADO['C06_total_leidas'] = len(leidos)
    RESULTADO['C06_archivos'] = {rel(r): len(v) for r, v in por_archivo.items()}


def c07_red_pareja():
    """lo que NetSend escribe lo tiene que leer NetReceive en el mismo orden y cantidad"""
    out = []
    for ruta, lineas in LIMPIO.items():
        texto = '\n'.join(lineas)
        m1 = re.search(r'\bNetSend\s*\(\s*BinaryWriter\s+(\w+)\s*\)', texto)
        m2 = re.search(r'\bNetReceive\s*\(\s*BinaryReader\s+(\w+)\s*\)', texto)
        if not (m1 and m2):
            if m1 or m2:
                out.append({'_ruta': ruta, 'donde': rel(ruta), 'detalle': 'solo hay NetSend o solo hay NetReceive'})
            continue
        escritas = len(re.findall(r'\b%s\.Write(?:Line)?\s*\(' % re.escape(m1.group(1)), texto))
        leidas = len(re.findall(r'\b%s\.Read[A-Za-z]*\s*\(' % re.escape(m2.group(1)), texto))
        if escritas != leidas:
            out.append({'_ruta': ruta, 'donde': rel(ruta), 'detalle': 'NetSend escribe %d campos y NetReceive lee %d' % (escritas, leidas)})
    RESULTADO['C07'] = informe('C07', 'red: escrituras y lecturas desparejas', out)


def c08_textos():
    """claves de texto usadas en el código que no existen en algún idioma"""
    claves = {}
    for nombre in ('es-ES', 'en-US', 'es-MX'):
        d = hjson.load(open(RAIZ / 'Localization' / ('%s_Mods.AethonMod.hjson' % nombre), encoding='utf-8'))

        def aplanar(x, prefijo=''):
            for k, v in x.items():
                # todas las claves relativas a Mods.AethonMod. (unas vienen ya con el prefijo)
                k = k[len('Mods.AethonMod.'):] if k.startswith('Mods.AethonMod.') else k
                clave = k if not prefijo else prefijo + '.' + k
                if isinstance(v, dict):
                    yield from aplanar(v, clave)
                else:
                    yield clave, v
        claves[nombre] = dict(aplanar(d))
    textos = claves['es-ES']
    out, dinamicas, vistas = [], [], set()
    PREFIJO = 'Mods.AethonMod.'
    for ruta, lineas in LIMPIO.items():
        for i, l in enumerate(lineas):
            # el segundo grupo distingue la clave completa ("X") de la que se arma con "+" ("X" + n)
            for mm in re.finditer(r'Language\.GetText(?:Value)?\(\s*"([^"]+)"(\s*\+)?', l):
                clave = mm.group(1)
                if not clave.startswith(PREFIJO):
                    continue
                relativa = clave[len(PREFIJO):]
                vistas.add(clave)
                if mm.group(2):
                    # clave dinámica: basta con que algún idioma tenga textos que empiecen así
                    if not any(k.startswith(relativa) for k in textos):
                        dinamicas.append('%s:%d · ningún texto de es-ES empieza por %s' % (ruta, i + 1, relativa))
                    continue
                faltan = [n for n in ('es-ES', 'en-US', 'es-MX') if relativa not in claves[n]]
                if faltan:
                    out.append({'_ruta': ruta, 'linea': i, 'detalle': 'la clave %s falta en: %s' % (relativa, ', '.join(faltan))})
    RESULTADO['C08'] = informe('C08', 'claves de texto usadas en el código y ausentes de un idioma', out)
    RESULTADO['C08_dinamicas'] = dinamicas
    print('  C08: %d claves literales revisadas · %d claves dinámicas' % (len(vistas), len(dinamicas)))
    diferencias = []
    base = set(claves['es-ES'])
    for n in ('en-US', 'es-MX'):
        diferencias.append('%s: %d claves que es-ES no tiene · a %s le faltan %d claves de es-ES' % (
            n, len(set(claves[n]) - base), n, len(base - set(claves[n]))))
    for n in ('en-US', 'es-MX'):
        RESULTADO['C08_%s_solo' % n] = sorted(set(claves[n]) - base)[:400]
        RESULTADO['C08_%s_faltan' % n] = sorted(base - set(claves[n]))[:400]
    return claves


def c09_formato(claves):
    """GetTextValue(clave, args): el texto pide tantos argumentos como su {n} mayor"""
    out = []
    for ruta, lineas in LIMPIO.items():
        for i, l in enumerate(lineas):
            mm = re.search(r'Language\.GetTextValue\(\s*"([^"]+)"', l)
            if not mm:
                continue
            texto = ' '.join(lineas[i:i + 6])
            inicio = mm.start() + len('Language.GetTextValue(')
            quiebre = False
            for mm2 in re.finditer(r'Language\.GetTextValue\(\s*"([^"]+)"\s*,', texto):
                clave = mm2.group(1)
                fin = texto.find(')', mm2.end())
                argumentos = texto[mm2.end():fin if fin > 0 else len(texto)]
                n = 1 + len(re.findall(r',(?=(?:[^"]*"[^"]*")*[^"]*$)', argumentos)) if argumentos.strip() else 0
                cuerpo = claves['es-ES'].get(clave)
                if not isinstance(cuerpo, str):
                    continue
                huecos = [int(x) for x in re.findall(r'\{(\d+)[^}]*\}', cuerpo)]
                if huecos and max(huecos) + 1 > n:
                    out.append({'_ruta': ruta, 'linea': i, 'detalle': '%s: el texto pide %d argumentos y la llamada trae %d' % (clave[len('Mods.AethonMod.'):], max(huecos) + 1, n)})
    RESULTADO['C09'] = informe('C09', 'texto con más huecos {n} que argumentos', out)


def c10_jugador_local_en_entidades():
    """Main.LocalPlayer en la lógica de un enemigo o proyectil: en multijugador es «el de esta pantalla»"""
    out = []
    for ruta, lineas in LIMPIO.items():
        r = rel(ruta)
        if not (r.startswith('Content/NPCs/') or r.startswith('Content/Projectiles/') or r.startswith('Content/Globals/')):
            continue
        texto = '\n'.join(lineas)
        usos = len(re.findall(r'Main\.LocalPlayer', texto))
        if not usos:
            continue
        guarda = re.search(r'Main\.myPlayer|NetmodeID\.|Main\.dedServ|Main\.netMode', texto)
        if not guarda:
            out.append({'_ruta': ruta, 'donde': r, 'detalle': '%d usos de Main.LocalPlayer y ninguna mirada a quién es el jugador de esta pantalla o al modo de red' % usos})
    RESULTADO['C10'] = informe('C10', 'Main.LocalPlayer en la lógica de entidades', out)


def c11_normalize_de_resta():
    """normalizar un vector de longitud 0 da NaN (el vector se separa de la pantalla)"""
    out = []
    for ruta, lineas in LIMPIO.items():
        for i, l in enumerate(lineas):
            m = re.search(r'\(([^()]*\S\s*-\s*[^()]*)\)\.Normalize\(\)|Vector2\.Normalize\(\s*([^,()]*\s-\s*[^,()]*)\s*\)', l)
            if not m:
                continue
            ventana = '\n'.join(lineas[max(0, i - 3):i + 1])
            if not re.search(r'Length\w*\(\s*\)\s*[<>!=]=?\s*[\d\.f]+|==\s*Vector2\.Zero|HasNaNs|LengthSquared', ventana):
                out.append({'_ruta': ruta, 'linea': i, 'detalle': 'normaliza una diferencia de posiciones sin mirar si mide 0'})
    RESULTADO['C11'] = informe('C11', 'Normalize sobre una diferencia de posiciones sin mirar la longitud', out)


def c12_interfaz_nula():
    """UserInterface que puede ser nulo: .Update() o .Draw() sin mirar"""
    out = []
    for ruta, lineas in LIMPIO.items():
        texto = '\n'.join(lineas)
        campos = re.findall(r'UserInterface\s+(\w+)\s*[;=]', texto)
        for i, l in enumerate(lineas):
            for c in campos:
                if re.search(r'(?<![\?\.])\b%s\s*\.(Update|Draw|DrawSpriteBatch)\s*\(' % re.escape(c), l):
                    previa = '\n'.join(lineas[max(0, i - 3):i + 1])
                    if not re.search(r'%s\s*!=\s*null|!\s*\(?\s*%s\s*==\s*null|if\s*\(\s*%s\s*\)|%s\s*\?\.' % ((re.escape(c),) * 4), previa):
                        out.append({'_ruta': ruta, 'linea': i, 'detalle': '«%s» (UserInterface) se usa sin mirar si es nulo' % c})
    RESULTADO['C12'] = informe('C12', 'interfaz de pantalla usada sin mirar si existe', out)


def c13_guardar_y_cargar():
    """guardar sin cargar (o al revés) pierde los datos; enviar sin recibir los descarta"""
    out = []
    for ruta, lineas in LIMPIO.items():
        texto = '\n'.join(lineas)
        parejas = [('SaveData', 'LoadData'), ('SaveWorldData', 'LoadWorldData'), ('NetSend', 'NetReceive'),
                   ('SyncPlayer', 'ReceivePlayerSync'), ('CopyClientState', 'SyncPlayer')]
        for a, b in parejas:
            ha = re.search(r'\b%s\s*\(' % a, texto) is not None
            hb = re.search(r'\b%s\s*\(' % b, texto) is not None
            if ha != hb:
                out.append({'_ruta': ruta, 'donde': rel(ruta), 'detalle': 'está %s y falta %s' % (a if ha else b, b if ha else a)})
    RESULTADO['C13'] = informe('C13', 'guardar/cargar y enviar/recibir sin pareja', out)


def c14_colecciones_estaticas():
    """una colección estática a la que solo se añade crece para siempre"""
    out = []
    for ruta, lineas in LIMPIO.items():
        texto = '\n'.join(lineas)
        for i, l in enumerate(lineas):
            m = re.search(r'\bstatic\s+(?:readonly\s+)?(?:[\w\.]*List|[\w\.]*Dictionary|[\w\.]*HashSet|[\w\.]*Queue)<', l)
            if m and not re.search(r'\.Remove\w*\(|\.Clear\(\)|\.TryTake\(|\.Dequeue\(|\.RemoveWhere\(|const\s', texto):
                out.append({'_ruta': ruta, 'linea': i, 'detalle': 'colección estática sin ninguna sentencia que vacíe o quite elementos en el archivo'})
    RESULTADO['C14'] = informe('C14', 'colecciones estáticas que nunca se vacían', out)


if __name__ == '__main__':
    trozos.append('BARRIDO DE PATRONES DE ERROR · v6.218 · %d archivos .cs' % len(ARCHIVOS))
    trozos.append('Un candidato es algo que hay que leer: no es un error hasta comprobarlo.')
    c01_proyectil_recien_nacido()
    c02_target_del_jugador()
    c03_busquedas_sin_nulo()
    c04_catch_vacio()
    c05_estaticos_mutables()
    c06_datos_guardados()
    c07_red_pareja()
    claves = c08_textos()
    c09_formato(claves)
    c10_jugador_local_en_entidades()
    c11_normalize_de_resta()
    c12_interfaz_nula()
    c13_guardar_y_cargar()
    c14_colecciones_estaticas()
    SALIDA_TXT.write_text('\n'.join(trozos) + '\n', encoding='utf-8')
    SALIDA_JSON.write_text(json.dumps(RESULTADO, ensure_ascii=False, indent=1), encoding='utf-8')
    print('barrido: %d archivos · %s' % (len(ARCHIVOS), SALIDA_TXT))
    for codigo, valor in RESULTADO.items():
        if isinstance(valor, list) and valor and isinstance(valor[0], dict) and 'detalle' in valor[0]:
            print('  %s: %d candidatos' % (codigo, len(valor)))
        elif isinstance(valor, list):
            print('  %s: %d entradas' % (codigo, len(valor)))
        else:
            print('  %s: %s' % (codigo, str(valor)[:200]))
