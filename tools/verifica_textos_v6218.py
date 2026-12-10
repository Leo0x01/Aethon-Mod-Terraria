#!/usr/bin/env python3
# verifica_textos_v6218.py — v6.218 — LAS CONTRADICCIONES DE TEXTOS, CONTRA EL CÓDIGO.
#   Solo lectura. Para cada texto que se contradice con otro, busca cuál de los dos
#   es el que el juego muestra de verdad (qué clave usa el código, cuántas cosas
#   crea). Imprime la evidencia; la conclusión se escribe en el informe.
import pathlib
import re
import sys

R = pathlib.Path('/home/z/my-project/mod/Aethon-Mod-Terraria')
M = R / 'AethonMod'
ES = (M / 'Localization/es-MX_Mods.AethonMod.hjson').read_text(encoding='utf-8').splitlines()
EN = (M / 'Localization/en-US_Mods.AethonMod.hjson').read_text(encoding='utf-8').splitlines()
SRC = [p for p in M.rglob('*.cs')]


def usa(clave, ancho=210, maximo=8):
    """dónde usa el código una clave de texto (por su último tramo)"""
    n = 0
    for p in SRC:
        for i, l in enumerate(p.read_text(encoding='utf-8', errors='replace').splitlines(), 1):
            if re.search(r'["\.]' + re.escape(clave) + r'["\.]', l):
                n += 1
                if n <= maximo:
                    print('     %s:%d  %s' % (p.relative_to(R), i, l.strip()[:ancho]))
    if n == 0:
        print('     (el código no usa la clave «%s»)' % clave)
    elif n > maximo:
        print('     … %d usos en total' % n)
    return n


print('═══ 1. LA FORMA ETERNA: ¿NIVEL (8 piezas) o DESPERTAR (12 partes)? ═══')
for k in ('HitoPieza', 'HitoManifestacion', 'Parte1', 'Parte12', 'TooltipPuerta'):
    usa(k, 170, 6)
print('--- el texto completo de HitoPieza1 y de FormaEterna.Parte2')
for i, l in enumerate(ES, 1):
    if re.search(r'^\s*HitoPieza[1-8]\s*:', l) or re.search(r'^\s*Parte[2-3]\s*:', l) or re.search(r'FormaEterna\s*:', l) or re.search(r'Despertar\s*:\s*\{', l):
        print('     L%d  %s' % (i, l.strip()[:300]))

print('\n═══ 2. ¿CIEN PELDAÑOS O CIENTO VEINTE PUERTAS? ═══')
for i in range(3118, 3136):
    print('     L%d  %s' % (i, ES[i - 1].rstrip()[:300]))
usa('CieloLaEscalera', 170, 4)

print('═══ 3. LOS OJOS: ¿ONCE O DIECISIETE? ═══')
print('--- el texto de la fila 2507 y sus vecinas (¿bajo qué clave está?)')
for i in range(2496, 2512):
    print('     L%d  %s' % (i, ES[i - 1].rstrip()[:230]))
print('--- cuántos ojos crea el jefe y cuántos miembros el escuadrón')
jefe = M / 'Content/NPCs/AethonSelladoMotorDivino.cs'
t = jefe.read_text(encoding='utf-8', errors='replace').splitlines()
for i, l in enumerate(t, 1):
    if re.search(r'Ojos|ojos|TotalOjos|CuantosOjos|for \(int \w+ = 0; \w+ < \d+', l) and i < 400:
        print('     MotorDivino:%d  %s' % (i, l.strip()[:200]))
n = 0
for p in SRC:
    tt = p.read_text(encoding='utf-8', errors='replace')
    for i, l in enumerate(tt.splitlines(), 1):
        if re.search(r'(?:const|int)\s+\w*(?:Ojos|Dagas|Escuadron|Miembros)\w*\s*=\s*\d+|Max\w*(?:Ojos|Dagas)\w*\s*=\s*\d+', l):
            print('     %s:%d  %s' % (p.relative_to(R), i, l.strip()[:200]))

print('\n═══ 4. LA IRA: ¿DESPERTAR 100? ¿DICE 50 EN ALGÚN SITIO? ═══')
for i, l in enumerate(ES, 1):
    if re.search(r'Ira', l) and re.search(r'\b50\b', l) and not l.lstrip().startswith('//'):
        print('     L%d  %s' % (i, l.strip()[:230]))
usa('RayoPruebaC', 170, 4)
for i, l in enumerate(ES, 1):
    if 'RayoPruebaC' in l:
        print('     L%d  %s' % (i, l.strip()[:230]))

print('\n═══ 5. CLAVES DE TEXTO SIN USO EN EL CÓDIGO (muestra) ═══')
for k in ('RequiemDelPulsarStaff', 'AgujeroAbsolutoStaff', 'Inquietud', 'GrimoireEternal', 'VozJefe', 'ChatPortador1'):
    usa(k, 150, 3)

print('\n═══ 6. EL ARCHIVO en-US: ¿CUÁNTO ESTÁ TRADUCIDO? ═══')


def parsear(lineas):
    """lee el hjson por sangría: clave: { … } y clave: valor (o texto en las líneas siguientes)"""
    raiz = {}
    pila = [(-1, raiz)]
    pend = None
    for linea in lineas:
        s = linea.rstrip('\n')
        if not s.strip() or s.strip().startswith('//') or s.strip().startswith('#'):
            continue
        sangria = len(s) - len(s.lstrip())
        m = re.match(r'^\s*([^\s:][^:]*?)\s*:\s*(.*)$', s)
        if not m:
            if pend is not None and sangria > pend[0]:
                pila[-1][1][pend[1]] = (pila[-1][1].get(pend[1], '') + ' ' + s.strip()).strip()
            continue
        clave, valor = m.group(1).strip().strip('"'), m.group(2).strip()
        while pila and sangria <= pila[-1][0] and len(pila) > 1:
            pila.pop()
        if valor == '{':
            hijo = {}
            pila[-1][1][clave] = hijo
            pila.append((sangria, hijo))
            pend = None
        else:
            pend = (sangria, clave)
            pila[-1][1][clave] = valor
    return raiz


def aplana(d, pref=''):
    for k, v in d.items():
        if isinstance(v, dict):
            yield from aplana(v, pref + k + '.')
        else:
            yield pref + k, v


es = dict(aplana(parsear(ES)))
en = dict(aplana(parsear(EN)))
comunes = [k for k in es if k in en]
iguales = [k for k in comunes if es[k] == en[k] and es[k].strip()]
print('   claves es-MX: %d · en-US: %d · en común: %d' % (len(es), len(en), len(comunes)))
print('   SOLO en es-MX (al inglés le faltan): %d' % len([k for k in es if k not in en]))
print('   SOLO en en-US: %d' % len([k for k in en if k not in es]))
print('   en común con el MISMO texto: %d de %d (%.1f %%)'
      % (len(iguales), len(comunes), 100.0 * len(iguales) / max(1, len(comunes))))
sin_puntos = [k for k in iguales if not re.search(r'[A-Za-zÁÉÍÓÚáéíóúññ¿¡]', es[k])]
print('   de los cuales sin letras (solo números/símbolos, no necesitan traducción): %d' % len(sin_puntos))
letras = [k for k in iguales if k not in sin_puntos]
print('   con letras iguales en los dos idiomas (¿sin traducir?): %d' % len(letras))
esp = re.compile(r'[áéíóúñ¿¡]| de | la | el | los | una | que | para | con ')
print('   …de ellas con palabras españolas evidentes: %d' % len([k for k in letras if esp.search(es[k])]))
print('   muestra de las que faltan solo en es-MX:')
for k in [k for k in es if k not in en][:12]:
    print('     %s = %s' % (k, es[k][:90]))
print('   muestra de las que son iguales con letras:')
for k in letras[:12]:
    print('     %s = %s' % (k, es[k][:90]))
print('   ¿hay valores con español en en-US bajo Furia/Oleadas? (claves que empiezan por Furia)')
fur = [k for k in en if k.startswith('Furia.') and k in es and es[k] == en[k]]
print('     %d de %d claves de Furia son idénticas en ambos idiomas' % (len(fur), len([k for k in en if k.startswith('Furia.')])))
print('FIN')
