#!/usr/bin/env python3
"""verifica_hallazgos_v6248.py — vuelve a contar, sobre el código tal como está hoy, los
números de la revisión del proyecto que irán al documento «Cambios desde la v6.220 e ideas».
No modifica nada: solo lee e imprime."""
import json
import re
import subprocess
from collections import Counter
from pathlib import Path

RAIZ = Path('/home/z/my-project/Aethon-Mod-Terraria')
MOD = RAIZ / 'AethonMod'
CS = sorted(MOD.rglob('*.cs'))
texto = {p: p.read_text(encoding='utf-8', errors='replace') for p in CS}
todo = '\n'.join(texto.values())

print('== 1. Commits y versiones ==')
log = subprocess.run(['git', 'log', '--reverse', '--format=%h\t%ad\t%s', '--date=short', 'v6.220..HEAD'],
                     cwd=RAIZ, capture_output=True, text=True).stdout.strip().split('\n')
print('commits desde v6.220:', len(log), '| del', log[0].split('\t')[1], 'al', log[-1].split('\t')[1])
contar = Counter()
for fila in log:
    for v in set(re.findall(r'v6\.(\d{3})(?!\d)', fila)):
        contar[v] += 1
print('entregas que nombran cada versión:', dict(sorted(contar.items())))

print('== 2. La cima 120 y el interior ==')
for p, t in texto.items():
    for m in re.finditer(r'new JefeDelCamino\(120,[^\n]*', t):
        print(' ', p.relative_to(MOD), '·', m.group(0)[:110])
print('  usos de SubmundoGrimorio.Activo fuera de su propio archivo:',
      sum(len(re.findall(r'SubmundoGrimorio\.Activo\b', t)) for p, t in texto.items()
          if p.name != 'SubmundoGrimorio.cs'))
print('  archivos que lo consultan:',
      sum(1 for p, t in texto.items() if p.name != 'SubmundoGrimorio.cs' and re.search(r'SubmundoGrimorio\.Activo\b', t)))

print('== 3. La voz en inglés ==')
PAT = re.compile(r'^(\s*)([A-Za-z0-9_]+):\s*(.*)$')


def claves(nombre):
    """Clave completa (puntos) → texto, siguiendo la indentación y las llaves del hjson."""
    out, pila = {}, []
    for linea in (MOD / 'Localization' / nombre).read_text(encoding='utf-8').split('\n'):
        m = PAT.match(linea)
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


es, en = claves('es-ES_Mods.AethonMod.hjson'), claves('en-US_Mods.AethonMod.hjson')
comunes = [k for k in es if k in en]
iguales = [k for k in comunes if es[k] == en[k]]
print('  claves de una línea: es', len(es), '· en', len(en), '· comunes', len(comunes),
      '| con el mismo texto en los dos idiomas:', len(iguales))
eco = [k for k in comunes if '.Eco.' in k]
print('  bloque Eco: claves', len(eco), '| idénticas en inglés:', sum(1 for k in eco if es[k] == en[k]))
bloques = Counter(k.rsplit('.', 1)[0].split('.')[-1] for k in iguales)
print('  dónde están las idénticas (última rama):', dict(bloques.most_common(8)))

print('== 4. El fragmento de resonancia ==')
for p, t in texto.items():
    if 'FragmentoDeResonancia' in t:
        print(' ', p.relative_to(MOD), '·', len(re.findall('FragmentoDeResonancia', t)), 'veces')

print('== 5. Texturas sin referencia por nombre ==')
pngs = sorted(MOD.rglob('*.png'))
sin_uso = [p for p in pngs if p.stem not in todo]
print('  PNG:', len(pngs), '| cuyo nombre no aparece en ningún .cs:', len(sin_uso))
carpetas = Counter(str(p.parent.relative_to(MOD)) for p in sin_uso)
for c, n in carpetas.most_common(8):
    print('   ', n, c)

print('== 6. Títulos escritos a mano en las bolsas ==')
bolsas = (MOD / 'Content/Items/Bolsas/BolsasCategorias.cs').read_text(encoding='utf-8')
titulos = re.findall(r'(?:Titulo|NombreCorto|Nota)\s*=>\s*"([^"]*)"', bolsas)
print('  textos de título, nombre corto y nota escritos a mano (sin clave de localización):', len(titulos),
      '| llamadas al sistema de textos del juego en el archivo:',
      len(re.findall(r'Language\.GetText|GetTextValue|Localization', bolsas)))

print('== 7. Proyectiles que nadie dispara ==')
clases = []
for p, t in texto.items():
    for m in re.finditer(r'class\s+(\w+)\s*:\s*ModProjectile\b', t):
        clases.append((m.group(1), p))


def menciones(nombre, p):
    fuera = sum(len(re.findall(r'\b' + nombre + r'\b', t)) for q, t in texto.items() if q != p)
    propia = len(re.findall(r'\b' + nombre + r'\b', texto[p]))
    return fuera, propia


sin_nombre_ajeno = [(c, p) for c, p in clases if menciones(c, p)[0] == 0]
sin_ninguna = [(c, p) for c, p in sin_nombre_ajeno if menciones(c, p)[1] <= 1]
print('  clases de proyectil:', len(clases), '| sin ninguna mención en otro archivo:', len(sin_nombre_ajeno),
      '| y nombradas una sola vez en el suyo (solo la declaración):', len(sin_ningunda) if False else len(sin_ninguna))
carp = Counter(str(p.parent.relative_to(MOD)) for _, p in sin_ninguna)
for c, n in carp.most_common(8):
    print('   ', n, c)
print('   ', ', '.join(sorted(c for c, _ in sin_ninguna)))

print('== 8. Lo que existe y poco se usa ==')
for nombre, pat in (('mascotas (projPet)', r'projPet\s*=\s*true'), ('tintes (ModDye)', r':\s*ModDye\b'),
                    ('logros (ModAchievement)', r'ModAchievement\b'), ('monturas (ModMount)', r':\s*ModMount\b'),
                    ('vecinos (ModNPC)', r':\s*ModNPC\b'), ('baldosas (ModTile)', r':\s*ModTile\b')):
    print(f'  {nombre}: {len(re.findall(pat, todo))}')

print('== 9. Las quince pruebas de la casa ==')
lista = Path('/home/z/my-project/arnes/salida/bancos_finales_v6248.txt').read_text(encoding='utf-8')
bancos = re.findall(r'^(\S+)\s+RESUMEN: (\d+) comprobaciones · BIEN (\d+) · MAL (\d+) · resultado: (\w+)', lista, re.M)
print('  bancos anotados:', len(bancos), '| comprobaciones:', sum(int(b[1]) for b in bancos),
      '| en rojo:', sum(1 for b in bancos if b[4] != 'VERDE'), '| LISTO:', 'LISTO' in lista)
